using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Tournaments;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaTournante.Api.Services;

/// <summary>
/// Un joueur fictif est un compte invité (est_invite) : sans e-mail ni mot de passe, il ne peut pas se connecter.
/// Il est créé pour un tournoi et supprimé quand on le retire.
/// </summary>
public sealed class FictionalPlayerService(
    AppDbContext dbContext,
    TimeProvider clock,
    ITournamentQueryService queryService) : IFictionalPlayerService
{
    private const string PostgresUniqueViolation = "23505";

    public async Task<IReadOnlyList<TournamentPlayerResponse>> AddAsync(
        int tournamentId,
        IReadOnlyList<string?>? pseudos,
        CancellationToken cancellationToken)
    {
        var requested = ValidatePseudos(pseudos);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.LockTournamentAsync(tournamentId, cancellationToken);
        var tournament = await LoadTournamentAsync(tournamentId, cancellationToken);
        TournamentRules.EnsureRegistrationIsOpen(tournament, clock.GetUtcNow().UtcDateTime);

        var freePlaces = tournament.PlayerCount - tournament.Participants.Count;
        if (requested.Count > freePlaces)
        {
            throw TournamentException.Conflict(freePlaces == 0
                ? "Le tournoi est complet."
                : $"Il ne reste que {freePlaces} place{(freePlaces > 1 ? "s" : "")}.");
        }

        await EnsurePseudosAreFreeAsync(requested, cancellationToken);

        var users = requested.Select(pseudo => new User { Pseudo = pseudo, IsGuest = true, IsAdmin = false }).ToList();
        dbContext.Users.AddRange(users);

        try
        {
            // Premier enregistrement : les comptes, pour connaître leurs identifiants.
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresUniqueViolation })
        {
            // Un compte a pris l'un de ces pseudos entre la vérification et l'enregistrement.
            throw TournamentException.Conflict("Un de ces pseudos vient d'être pris : choisis-en un autre.");
        }

        var nextSeed = (tournament.Participants.Max(p => p.Seed) ?? 0) + 1;
        foreach (var user in users)
        {
            tournament.Participants.Add(new TournamentParticipant { TournamentId = tournament.Id, UserId = user.Id, Seed = nextSeed++ });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await queryService.GetPlayersAsync(tournamentId, TournamentViewer.System, cancellationToken))!;
    }

    public const int MaxSuggestions = 512;

    public async Task<IReadOnlyList<string>> SuggestAsync(int count, CancellationToken cancellationToken)
    {
        count = Math.Clamp(count, 1, MaxSuggestions);
        var suggestions = new List<string>(count);

        var names = FictionalNames.Names.OrderBy(_ => Random.Shared.Next()).ToList();
        suggestions.AddRange((await FreeAmongAsync(names, cancellationToken)).Take(count));

        // Liste épuisée : on numérote, par lots, en sautant les numéros déjà pris.
        for (var start = 1; suggestions.Count < count; start += MaxSuggestions)
        {
            var numbered = Enumerable.Range(start, MaxSuggestions).Select(FictionalNames.Numbered).ToList();
            suggestions.AddRange((await FreeAmongAsync(numbered, cancellationToken)).Take(count - suggestions.Count));
        }

        return suggestions;
    }

    /// <summary>Les candidats qu'aucun compte n'utilise (comparaison insensible à la casse), dans leur ordre.</summary>
    private async Task<List<string>> FreeAmongAsync(List<string> candidates, CancellationToken cancellationToken)
    {
        var lowered = candidates.Select(name => name.ToLower()).ToList();
        var taken = (await dbContext.Users
                .Where(u => u.Pseudo != null && lowered.Contains(u.Pseudo.ToLower()))
                .Select(u => u.Pseudo!.ToLower())
                .ToListAsync(cancellationToken))
            .ToHashSet();

        return candidates.Where(name => !taken.Contains(name.ToLower())).ToList();
    }

    public async Task RemoveAsync(int tournamentId, int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.LockTournamentAsync(tournamentId, cancellationToken);
        var tournament = await LoadTournamentAsync(tournamentId, cancellationToken);
        TournamentRules.EnsureRegistrationIsOpen(tournament, clock.GetUtcNow().UtcDateTime);

        var participant = tournament.Participants.SingleOrDefault(p => p.UserId == userId)
            ?? throw TournamentException.For("UserId", "Ce joueur n'est pas inscrit à ce tournoi.", 404);

        var user = await dbContext.Users.SingleAsync(u => u.Id == userId, cancellationToken);
        if (!user.IsGuest)
        {
            throw TournamentException.Conflict("Seuls les joueurs fictifs peuvent être retirés.");
        }

        // Les seeds restent 1..N sans trou : le lancement l'exige.
        foreach (var other in tournament.Participants.Where(p => p.Seed > participant.Seed))
        {
            other.Seed--;
        }

        tournament.Participants.Remove(participant);
        dbContext.TournamentParticipants.Remove(participant);

        var isUsedElsewhere = await dbContext.TournamentParticipants
            .AnyAsync(p => p.UserId == userId && p.TournamentId != tournamentId, cancellationToken);
        if (!isUsedElsewhere)
        {
            dbContext.Users.Remove(user);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Tournament> LoadTournamentAsync(int tournamentId, CancellationToken cancellationToken) =>
        await dbContext.Tournaments
            .Include(t => t.Status)
            .Include(t => t.Participants)
            .SingleOrDefaultAsync(t => t.Id == tournamentId, cancellationToken)
        ?? throw TournamentException.For("Id", "Tournoi introuvable.", 404);

    /// <summary>Pseudos sans espaces autour, valides et distincts entre eux. Les erreurs visent « Pseudos[i] ».</summary>
    private static List<string> ValidatePseudos(IReadOnlyList<string?>? pseudos)
    {
        var requested = (pseudos ?? []).Select(pseudo => pseudo?.Trim() ?? string.Empty).ToList();
        if (requested.Count == 0)
        {
            throw TournamentException.For("Pseudos", "Ajoute au moins un joueur fictif.");
        }

        var errors = new Dictionary<string, string[]>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < requested.Count; i++)
        {
            var error = AuthValidator.PseudoError(requested[i])
                ?? (seen.Add(requested[i]) ? null : "Ce pseudo apparaît deux fois dans la liste.");
            if (error is not null)
            {
                errors[$"Pseudos[{i}]"] = [error];
            }
        }

        if (errors.Count > 0)
        {
            throw new TournamentException(errors);
        }

        return requested;
    }

    /// <summary>Le pseudo est unique sur tous les comptes (index lower(pseudo)), joueurs fictifs compris.</summary>
    private async Task EnsurePseudosAreFreeAsync(List<string> requested, CancellationToken cancellationToken)
    {
        var lowered = requested.Select(pseudo => pseudo.ToLower()).ToList();
        var taken = await dbContext.Users
            .Where(u => u.Pseudo != null && lowered.Contains(u.Pseudo.ToLower()))
            .Select(u => u.Pseudo!.ToLower())
            .ToListAsync(cancellationToken);

        if (taken.Count == 0)
        {
            return;
        }

        var errors = new Dictionary<string, string[]>();
        for (var i = 0; i < requested.Count; i++)
        {
            if (taken.Contains(lowered[i]))
            {
                errors[$"Pseudos[{i}]"] = [$"« {requested[i]} » est déjà pris."];
            }
        }

        throw new TournamentException(errors, 409);
    }
}

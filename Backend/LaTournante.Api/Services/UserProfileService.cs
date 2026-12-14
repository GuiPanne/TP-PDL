using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Users;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class UserProfileService(AppDbContext dbContext) : IUserProfileService
{
    public const string Finished = "finished";
    public const string Ongoing = "ongoing";
    public const string Upcoming = "upcoming";

    public async Task<PlayerProfileResponse?> GetProfileAsync(int userId, int requesterId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.Pseudo, u.IsGuest })
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return null;
        }

        var isSelf = userId == requesterId;
        var rows = await dbContext.TournamentParticipants
            .AsNoTracking()
            .Where(p => p.UserId == userId && (isSelf || p.Tournament.IsPublic))
            .Select(p => new
            {
                p.TournamentId,
                p.Tournament.Name,
                // La catégorie affichée est le jeu du tournoi (la colonne libre « categorie » a été remplacée par Jeu).
                Category = p.Tournament.Game != null ? p.Tournament.Game.Name : null,
                p.Tournament.StartsAt,
                p.Tournament.PlayerCount,
                p.Seed,
                p.FinalRank,
                p.Tournament.IsFinished,
                Status = p.Tournament.Status.Label
            })
            .ToListAsync(cancellationToken);

        var history = rows
            .Select(row => new PlayerHistoryEntry(
                row.TournamentId,
                row.Name,
                row.Category,
                row.StartsAt,
                row.PlayerCount,
                row.Seed,
                row.FinalRank,
                StateOf(row.IsFinished, row.Status)))
            .Where(entry => isSelf || entry.State == Finished)
            // Du plus récent au plus ancien ; sans date de début, un tournoi à venir passe en premier.
            .OrderByDescending(entry => entry.StartsAt ?? DateTime.MaxValue)
            .ThenBy(entry => entry.Name)
            .ToList();

        return new PlayerProfileResponse(user.Id, user.Pseudo ?? string.Empty, user.IsGuest, history);
    }

    private static string StateOf(bool isFinished, string status)
    {
        if (isFinished || string.Equals(status, TournamentRules.FinishedStatus, StringComparison.OrdinalIgnoreCase))
        {
            return Finished;
        }

        return string.Equals(status, TournamentRules.RunningStatus, StringComparison.OrdinalIgnoreCase) ? Ongoing : Upcoming;
    }
}

using LaTournante.Api.Data;
using LaTournante.Api.Domain;
using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class TournamentAccessService(AppDbContext dbContext) : ITournamentAccessService
{
    private const string ForbiddenMessage = "Seul l'organisateur du tournoi ou un administrateur peut le gérer.";

    public async Task EnsureCanManageTournamentAsync(int tournamentId, TournamentViewer viewer, CancellationToken cancellationToken)
    {
        var tournament = await dbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == tournamentId)
            .Select(t => new { t.IsPublic, t.OrganizerId })
            .SingleOrDefaultAsync(cancellationToken);

        Ensure(tournament?.IsPublic, tournament?.OrganizerId, viewer, "Tournoi introuvable.");
    }

    public async Task EnsureCanManageMatchAsync(int matchId, TournamentViewer viewer, CancellationToken cancellationToken)
    {
        var fromGroup = await dbContext.Set<TournamentMatch>()
            .AsNoTracking()
            .Where(m => m.Id == matchId && m.GroupId != null)
            .Select(m => new { m.Group!.Tournament.IsPublic, m.Group.Tournament.OrganizerId })
            .SingleOrDefaultAsync(cancellationToken);

        var tournament = fromGroup ?? await dbContext.Set<BracketMatch>()
            .AsNoTracking()
            .Where(bm => bm.MatchId == matchId)
            .Select(bm => new { bm.Bracket.Tournament.IsPublic, bm.Bracket.Tournament.OrganizerId })
            .SingleOrDefaultAsync(cancellationToken);

        Ensure(tournament?.IsPublic, tournament?.OrganizerId, viewer, "Match introuvable.");
    }

    private static void Ensure(bool? isPublic, int? organizerId, TournamentViewer viewer, string notFoundMessage)
    {
        if (isPublic is null)
        {
            throw TournamentException.For("Id", notFoundMessage, 404);
        }

        if (viewer.CanManage(organizerId))
        {
            return;
        }

        // Un tournoi privé reste invisible pour les autres comptes : on ne révèle pas qu'il existe.
        throw isPublic.Value
            ? TournamentException.For("Tournament", ForbiddenMessage, 403)
            : TournamentException.For("Id", notFoundMessage, 404);
    }
}

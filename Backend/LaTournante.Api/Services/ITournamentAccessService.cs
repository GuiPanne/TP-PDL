using LaTournante.Api.Domain;

namespace LaTournante.Api.Services;

/// <summary>Un tournoi se gère par son organisateur ou par un administrateur.</summary>
public interface ITournamentAccessService
{
    /// <summary>404 si le tournoi n'existe pas (ou est privé et invisible), 403 si le compte ne peut pas le gérer.</summary>
    Task EnsureCanManageTournamentAsync(int tournamentId, TournamentViewer viewer, CancellationToken cancellationToken);

    /// <summary>Même contrôle, à partir d'un match du tournoi.</summary>
    Task EnsureCanManageMatchAsync(int matchId, TournamentViewer viewer, CancellationToken cancellationToken);
}

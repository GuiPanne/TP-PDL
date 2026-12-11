using System.Security.Claims;

namespace LaTournante.Api.Domain;

/// <summary>
/// Qui consulte ou gère un tournoi. Un tournoi privé n'est visible que par son organisateur et les administrateurs.
/// </summary>
public sealed record TournamentViewer(int? UserId, bool IsAdmin)
{
    public static readonly TournamentViewer Anonymous = new(null, false);

    /// <summary>Lecture interne (après un contrôle d'accès) : voit tous les tournois.</summary>
    public static readonly TournamentViewer System = new(null, true);

    public static TournamentViewer From(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || !int.TryParse(principal.FindFirst("sub")?.Value, out var userId))
        {
            return Anonymous;
        }

        return new TournamentViewer(userId, principal.IsInRole(Roles.Admin));
    }

    public bool CanManage(int? organizerId) => IsAdmin || (UserId is not null && organizerId == UserId);
}

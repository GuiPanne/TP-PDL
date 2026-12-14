using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Data;

internal static class TournamentLocking
{
    /// <summary>
    /// Verrouille la ligne du tournoi jusqu'à la fin de la transaction en cours : les opérations concurrentes
    /// sur ce tournoi (lancement, inscriptions) passent l'une après l'autre. Sans effet hors PostgreSQL (tests).
    /// </summary>
    public static async Task LockTournamentAsync(this AppDbContext dbContext, int tournamentId, CancellationToken cancellationToken)
    {
        if (dbContext.Database.ProviderName != "Npgsql.EntityFrameworkCore.PostgreSQL")
        {
            return;
        }

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id_tournoi FROM tournoi WHERE id_tournoi = {tournamentId} FOR UPDATE",
            cancellationToken);
    }
}

namespace LaTournante.Api.Services;

public interface IMatchResultService
{
    Task SetWinnerAsync(int matchId, int winnerUserId, CancellationToken cancellationToken);
}

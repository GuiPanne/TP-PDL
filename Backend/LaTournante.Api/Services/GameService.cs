using LaTournante.Api.Data;
using LaTournante.Api.DTOs.Games;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Services;

public sealed class GameService(AppDbContext dbContext) : IGameService
{
    public async Task<IReadOnlyList<GameResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Games
            .AsNoTracking()
            .OrderBy(game => game.Name)
            .Select(game => new GameResponse(game.Id, game.Name))
            .ToListAsync(cancellationToken);
}

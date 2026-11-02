using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Tests;

public sealed class OpenTournamentServiceTests
{
    [Fact]
    public async Task GetOpenAsync_ReturnsPublicTournamentWithFutureDate()
    {
        var tournament = CreateTournament("Public", DateTime.UtcNow.AddDays(1));
        await using var dbContext = CreateDbContext(tournament);

        var result = await new OpenTournamentService(dbContext).GetOpenAsync(CancellationToken.None);

        Assert.Contains(result, item => item.Id == tournament.Id);
    }

    [Fact]
    public async Task GetOpenAsync_ReturnsPublicTournamentWithoutStartDate()
    {
        var tournament = CreateTournament("Public", null);
        await using var dbContext = CreateDbContext(tournament);

        var result = await new OpenTournamentService(dbContext).GetOpenAsync(CancellationToken.None);

        Assert.Contains(result, item => item.Id == tournament.Id);
    }

    [Fact]
    public async Task GetOpenAsync_ExcludesPrivateTournament()
    {
        var tournament = CreateTournament("Privé", DateTime.UtcNow.AddDays(1));
        await using var dbContext = CreateDbContext(tournament);

        var result = await new OpenTournamentService(dbContext).GetOpenAsync(CancellationToken.None);

        Assert.DoesNotContain(result, item => item.Id == tournament.Id);
    }

    [Fact]
    public async Task GetOpenAsync_ExcludesTournamentWithPastStartDate()
    {
        var tournament = CreateTournament("Public", DateTime.UtcNow.AddDays(-1));
        await using var dbContext = CreateDbContext(tournament);

        var result = await new OpenTournamentService(dbContext).GetOpenAsync(CancellationToken.None);

        Assert.DoesNotContain(result, item => item.Id == tournament.Id);
    }

    private static AppDbContext CreateDbContext(params Tournament[] tournaments)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var dbContext = new AppDbContext(options);
        dbContext.Tournaments.AddRange(tournaments);
        dbContext.SaveChanges();
        return dbContext;
    }

    private static Tournament CreateTournament(string status, DateTime? startsAt) => new()
    {
        Id = Random.Shared.Next(1, int.MaxValue),
        Name = "Tournoi test",
        StartsAt = startsAt,
        Status = new TournamentStatus { Label = status }
    };
}

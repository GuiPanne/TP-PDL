using LaTournante.Api.Domain;
using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Tests;

public sealed class TournamentQueryServiceTests
{
    [Fact]
    public async Task GetAllAsync_ReturnsPublicTournamentsWhateverTheirStatusOrDate()
    {
        var open = CreateTournament("Inscriptions ouvertes", DateTime.UtcNow.AddDays(1));
        var ongoing = CreateTournament("En cours", DateTime.UtcNow.AddDays(-1), isPublic: true);
        var finished = CreateTournament("Terminé", DateTime.UtcNow.AddDays(-30), isPublic: true);
        var undated = CreateTournament("Inscriptions ouvertes", null);
        await using var dbContext = CreateDbContext(open, ongoing, finished, undated);

        var result = await new TournamentQueryService(dbContext).GetAllAsync(CancellationToken.None);

        Assert.Equal(4, result.Count);
        Assert.Contains(result, item => item.Id == ongoing.Id && item.Status == "En cours");
        Assert.Contains(result, item => item.Id == finished.Id && item.Status == "Terminé");
    }

    [Fact]
    public async Task GetAllAsync_ExcludesPrivateTournaments()
    {
        var tournament = CreateTournament("Privé", DateTime.UtcNow.AddDays(1));
        await using var dbContext = CreateDbContext(tournament);

        var result = await new TournamentQueryService(dbContext).GetAllAsync(CancellationToken.None);

        Assert.DoesNotContain(result, item => item.Id == tournament.Id);
    }

    [Fact]
    public async Task GetAllAsync_SortsByStartDate_UndatedLast()
    {
        var later = CreateTournament("Inscriptions ouvertes", DateTime.UtcNow.AddDays(10));
        var undated = CreateTournament("Inscriptions ouvertes", null);
        var earlier = CreateTournament("Terminé", DateTime.UtcNow.AddDays(-10), isPublic: true);
        await using var dbContext = CreateDbContext(later, undated, earlier);

        var result = await new TournamentQueryService(dbContext).GetAllAsync(CancellationToken.None);

        Assert.Equal(new[] { earlier.Id, later.Id, undated.Id }, result.Select(item => item.Id));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTournamentDetails()
    {
        var tournament = CreateTournament("Inscriptions ouvertes", DateTime.UtcNow.AddDays(1));
        tournament.Description = "Description du tournoi";
        tournament.PlayerCount = 8;
        await using var dbContext = CreateDbContext(tournament);

        var result = await new TournamentQueryService(dbContext).GetByIdAsync(tournament.Id, TournamentViewer.Anonymous, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(tournament.Name, result.Name);
        Assert.Equal(tournament.Description, result.Description);
        Assert.Equal(tournament.PlayerCount, result.PlayerCount);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNullForPrivateTournament()
    {
        var tournament = CreateTournament("Privé", DateTime.UtcNow.AddDays(1));
        await using var dbContext = CreateDbContext(tournament);

        var result = await new TournamentQueryService(dbContext).GetByIdAsync(tournament.Id, TournamentViewer.Anonymous, CancellationToken.None);

        Assert.Null(result);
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

    private static Tournament CreateTournament(string status, DateTime? startsAt, bool? isPublic = null) => new()
    {
        Id = Random.Shared.Next(1, int.MaxValue),
        Name = "Tournoi test",
        IsPublic = isPublic ?? status == "Inscriptions ouvertes",
        StartsAt = startsAt,
        Status = new TournamentStatus { Label = status }
    };
}

public sealed class UserTournamentServiceTests
{
    [Fact]
    public async Task GetForUserAsync_ReturnsAllAssociatedTournamentsAndExcludesOthers()
    {
        var userId = 17;
        var first = CreateTournament("Privé", DateTime.UtcNow.AddDays(-2));
        var second = CreateTournament("Inscriptions ouvertes", DateTime.UtcNow.AddDays(2));
        var otherUsersTournament = CreateTournament("Inscriptions ouvertes", DateTime.UtcNow.AddDays(1));
        await using var dbContext = CreateDbContext(first, second, otherUsersTournament);
        dbContext.TournamentParticipants.AddRange(
            new TournamentParticipant { Tournament = first, UserId = userId },
            new TournamentParticipant { Tournament = second, UserId = userId },
            new TournamentParticipant { Tournament = otherUsersTournament, UserId = userId + 1 });
        await dbContext.SaveChangesAsync();

        var result = await new UserTournamentService(dbContext).GetForUserAsync(userId, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, tournament => tournament.Id == first.Id);
        Assert.Contains(result, tournament => tournament.Id == second.Id);
        Assert.DoesNotContain(result, tournament => tournament.Id == otherUsersTournament.Id);
    }

    [Fact]
    public async Task GetForUserAsync_ReturnsEmptyListWhenUserHasNoTournaments()
    {
        await using var dbContext = CreateDbContext();

        var result = await new UserTournamentService(dbContext).GetForUserAsync(17, CancellationToken.None);

        Assert.Empty(result);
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

    private static Tournament CreateTournament(string status, DateTime startsAt) => new()
    {
        Id = Random.Shared.Next(1, int.MaxValue),
        Name = $"Tournoi {Guid.NewGuid():N}",
        IsPublic = status == "Inscriptions ouvertes",
        StartsAt = startsAt,
        Status = new TournamentStatus { Label = status }
    };
}

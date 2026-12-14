using Microsoft.EntityFrameworkCore;
using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<TournamentStatus> TournamentStatuses => Set<TournamentStatus>();
    public DbSet<TournamentParticipant> TournamentParticipants => Set<TournamentParticipant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Game> Games => Set<Game>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        TournamentCreationModel.Configure(modelBuilder);
        modelBuilder.Entity<Tournament>(entity =>
        {
            entity.ToTable("tournoi");
            entity.HasKey(tournament => tournament.Id);
            entity.Property(tournament => tournament.Id).HasColumnName("id_tournoi");
            entity.Property(tournament => tournament.Name).HasColumnName("nom");
            entity.Property(tournament => tournament.Description).HasColumnName("description");
            entity.Property(tournament => tournament.StartsAt).HasColumnName("date_deb");
            entity.Property(tournament => tournament.IsFinished).HasColumnName("est_fini");
            entity.Property(tournament => tournament.PlayerCount).HasColumnName("nb_joueurs");
            entity.Property(tournament => tournament.HasGroups).HasColumnName("a_poule");
            entity.Property(tournament => tournament.HasLosersBracket).HasColumnName("a_loser_bracket");
            entity.Property(tournament => tournament.EndsAt).HasColumnName("date_fin");
            entity.Property(tournament => tournament.StatusId).HasColumnName("id_statut");
            entity.HasOne(tournament => tournament.Status)
                .WithMany()
                .HasForeignKey(tournament => tournament.StatusId);
        });

        modelBuilder.Entity<TournamentStatus>(entity =>
        {
            entity.ToTable("statut");
            entity.HasKey(status => status.Id);
            entity.Property(status => status.Id).HasColumnName("id_statut");
            entity.Property(status => status.Label).HasColumnName("libelle");
            entity.Property(status => status.Description).HasColumnName("description");
        });

        modelBuilder.Entity<TournamentParticipant>(entity =>
        {
            entity.ToTable("participer");
            entity.HasKey(participant => new { participant.TournamentId, participant.UserId });
            entity.Property(participant => participant.TournamentId).HasColumnName("id_tournoi");
            entity.Property(participant => participant.UserId).HasColumnName("id_utilisateur");
            entity.Property(participant => participant.Seed).HasColumnName("seed");
            entity.Property(participant => participant.FinalRank).HasColumnName("classement_final");
            entity.HasOne(participant => participant.Tournament)
                .WithMany(tournament => tournament.Participants)
                .HasForeignKey(participant => participant.TournamentId);
        });
    }
}

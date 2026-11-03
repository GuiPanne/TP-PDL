using LaTournante.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LaTournante.Api.Data;

internal static class TournamentCreationModel
{
    public static void Configure(ModelBuilder model)
    {
        var tournament = model.Entity<Tournament>();
        tournament.Property(x => x.IsPublic).HasColumnName("est_public");
        tournament.Property(x => x.StartsAt).HasColumnType("timestamp without time zone");
        tournament.Property(x => x.EndsAt).HasColumnType("timestamp without time zone");
        tournament.Property(x => x.Category).HasColumnName("categorie").HasMaxLength(50);
        tournament.Property(x => x.Game).HasColumnName("jeu").HasMaxLength(50);
        tournament.Property(x => x.Location).HasColumnName("lieu").HasMaxLength(100);
        tournament.Property(x => x.RegistrationClosesAt).HasColumnName("date_cloture_inscriptions").HasColumnType("timestamp without time zone");

        var user = model.Entity<TournamentPlayer>();
        user.ToTable("utilisateur");
        user.HasKey(x => x.Id);
        user.Property(x => x.Id).HasColumnName("id_utilisateur");
        user.Property(x => x.Pseudo).HasColumnName("pseudo");
        model.Entity<TournamentParticipant>().HasOne<TournamentPlayer>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        var group = model.Entity<TournamentGroup>();
        group.ToTable("poule");
        group.HasKey(x => x.Id);
        group.Property(x => x.Id).HasColumnName("id_poule");
        group.Property(x => x.Name).HasColumnName("nom");
        group.Property(x => x.QualifiedPlayerCount).HasColumnName("nb_joueur_qualifie");
        group.Property(x => x.TournamentId).HasColumnName("id_tournoi");
        group.HasOne(x => x.Tournament).WithMany(x => x.Groups).HasForeignKey(x => x.TournamentId);

        var groupPlayer = model.Entity<GroupPlayer>();
        groupPlayer.ToTable("est_dans");
        groupPlayer.HasKey(x => new { x.UserId, x.GroupId });
        groupPlayer.Property(x => x.UserId).HasColumnName("id_utilisateur");
        groupPlayer.Property(x => x.GroupId).HasColumnName("id_poule");
        groupPlayer.HasOne(x => x.Group).WithMany(x => x.Players).HasForeignKey(x => x.GroupId);
        groupPlayer.HasOne<TournamentPlayer>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        var bracket = model.Entity<TournamentBracket>();
        bracket.ToTable("arbre");
        bracket.HasKey(x => x.Id);
        bracket.Property(x => x.Id).HasColumnName("id_arbre");
        bracket.Property(x => x.Type).HasColumnName("type");
        bracket.Property(x => x.TournamentId).HasColumnName("id_tournoi");
        bracket.HasOne(x => x.Tournament).WithMany(x => x.Brackets).HasForeignKey(x => x.TournamentId);

        var match = model.Entity<TournamentMatch>();
        match.ToTable("combat");
        match.HasKey(x => x.Id);
        match.Property(x => x.Id).HasColumnName("id_combat");
        match.Property(x => x.ScheduledAt).HasColumnName("date_match").HasColumnType("timestamp without time zone");
        match.Property(x => x.PlayerOneWon).HasColumnName("j_1_gagne");
        match.Property(x => x.PlayerTwoWon).HasColumnName("j_2_gagne");
        match.Property(x => x.GroupId).HasColumnName("id_poule");
        match.Property(x => x.GroupRound).HasColumnName("tour_poule");
        match.Property(x => x.GroupPosition).HasColumnName("position_poule");
        match.Property(x => x.IsConditional).HasColumnName("est_conditionnel");
        match.HasOne(x => x.Group).WithMany(x => x.Matches).HasForeignKey(x => x.GroupId);

        var matchPlayer = model.Entity<MatchPlayer>();
        matchPlayer.ToTable("jouer");
        matchPlayer.HasKey(x => new { x.UserId, x.MatchId });
        matchPlayer.Property(x => x.UserId).HasColumnName("id_utilisateur");
        matchPlayer.Property(x => x.MatchId).HasColumnName("id_combat");
        matchPlayer.Property(x => x.Slot).HasColumnName("slot");
        matchPlayer.Property(x => x.Score).HasColumnName("score");
        matchPlayer.HasOne(x => x.Match).WithMany(x => x.Players).HasForeignKey(x => x.MatchId);
        matchPlayer.HasOne<TournamentPlayer>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        var bracketMatch = model.Entity<BracketMatch>();
        bracketMatch.ToTable("dans_arbre");
        bracketMatch.HasKey(x => x.MatchId);
        bracketMatch.Property(x => x.MatchId).HasColumnName("id_combat");
        bracketMatch.Property(x => x.BracketId).HasColumnName("id_arbre");
        bracketMatch.Property(x => x.Round).HasColumnName("round");
        bracketMatch.Property(x => x.Position).HasColumnName("pos");
        bracketMatch.HasOne(x => x.Match).WithOne().HasForeignKey<BracketMatch>(x => x.MatchId);
        bracketMatch.HasOne(x => x.Bracket).WithMany(x => x.Matches).HasForeignKey(x => x.BracketId);

        var winner = model.Entity<WinnerRoute>();
        winner.ToTable("gagnant_vers");
        winner.HasKey(x => x.SourceMatchId);
        winner.Property(x => x.SourceMatchId).HasColumnName("id_combat").ValueGeneratedNever();
        winner.Property(x => x.TargetMatchId).HasColumnName("id_combat_1");
        winner.Property(x => x.Slot).HasColumnName("slot_cible");
        winner.HasOne(x => x.Source).WithMany().HasForeignKey(x => x.SourceMatchId).OnDelete(DeleteBehavior.Restrict);
        winner.HasOne(x => x.Target).WithMany().HasForeignKey(x => x.TargetMatchId).OnDelete(DeleteBehavior.Restrict);

        var loser = model.Entity<LoserRoute>();
        loser.ToTable("perdant_vers");
        loser.HasKey(x => x.SourceMatchId);
        loser.Property(x => x.SourceMatchId).HasColumnName("id_combat").ValueGeneratedNever();
        loser.Property(x => x.TargetMatchId).HasColumnName("id_combat_1");
        loser.Property(x => x.Slot).HasColumnName("slot_cible");
        loser.HasOne(x => x.Source).WithMany().HasForeignKey(x => x.SourceMatchId).OnDelete(DeleteBehavior.Restrict);
        loser.HasOne(x => x.Target).WithMany().HasForeignKey(x => x.TargetMatchId).OnDelete(DeleteBehavior.Restrict);

        var qualification = model.Entity<GroupQualificationRoute>();
        qualification.ToTable("qualifie_vers");
        qualification.HasKey(x => new { x.GroupId, x.Rank });
        qualification.Property(x => x.GroupId).HasColumnName("id_poule");
        qualification.Property(x => x.Rank).HasColumnName("rang");
        qualification.Property(x => x.MatchId).HasColumnName("id_combat");
        qualification.Property(x => x.Slot).HasColumnName("slot_cible");
        qualification.HasIndex(x => new { x.MatchId, x.Slot }).IsUnique();
        qualification.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        qualification.HasOne(x => x.Match).WithMany().HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Restrict);

        var entry = model.Entity<TournamentSeed>();
        entry.ToTable("place_tournoi");
        entry.HasKey(x => new { x.TournamentId, x.Seed });
        entry.Property(x => x.TournamentId).HasColumnName("id_tournoi");
        entry.Property(x => x.Seed).HasColumnName("seed");
        entry.Property(x => x.UserId).HasColumnName("id_utilisateur");
        entry.Property(x => x.GroupId).HasColumnName("id_poule");
        entry.HasOne(x => x.Tournament).WithMany().HasForeignKey(x => x.TournamentId);
        entry.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        entry.HasOne<TournamentPlayer>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        var seedRoute = model.Entity<SeedRoute>();
        seedRoute.ToTable("seed_vers");
        seedRoute.HasKey(x => new { x.TournamentId, x.Seed, x.MatchId });
        seedRoute.Property(x => x.TournamentId).HasColumnName("id_tournoi");
        seedRoute.Property(x => x.Seed).HasColumnName("seed");
        seedRoute.Property(x => x.MatchId).HasColumnName("id_combat");
        seedRoute.Property(x => x.Slot).HasColumnName("slot_cible");
        seedRoute.HasIndex(x => new { x.MatchId, x.Slot }).IsUnique();
        seedRoute.HasOne(x => x.Entry).WithMany().HasForeignKey(x => new { x.TournamentId, x.Seed }).OnDelete(DeleteBehavior.Restrict);
        seedRoute.HasOne(x => x.Match).WithMany().HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Restrict);
    }
}

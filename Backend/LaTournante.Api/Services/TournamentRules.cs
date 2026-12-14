using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Services;

/// <summary>Règles métier partagées par plusieurs services (inscriptions, joueurs fictifs, déroulé).</summary>
internal static class TournamentRules
{
    public const string OpenStatus = "Inscriptions ouvertes";
    public const string RunningStatus = "En cours";
    public const string FinishedStatus = "Terminé";

    public static bool HasStatus(Tournament tournament, string label) =>
        string.Equals(tournament.Status.Label, label, StringComparison.OrdinalIgnoreCase);

    /// <summary>On ne peut ajouter ou retirer des inscrits que si le tournoi accepte encore les inscriptions.</summary>
    public static void EnsureRegistrationIsOpen(Tournament tournament, DateTime now)
    {
        if (tournament.IsFinished || !HasStatus(tournament, OpenStatus))
        {
            throw TournamentException.Conflict("Les inscriptions de ce tournoi sont closes.");
        }

        // Les dates sont stockées en UTC, sans fuseau.
        if (tournament.RegistrationClosesAt is { } closesAt && closesAt <= now)
        {
            throw TournamentException.Conflict("La date limite d'inscription est passée.");
        }

        if (tournament.StartsAt is { } startsAt && startsAt <= now)
        {
            throw TournamentException.Conflict("Le tournoi a déjà commencé.");
        }
    }
}

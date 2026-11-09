using LaTournante.Api.DTOs.Tournaments;

namespace LaTournante.Api.Services;

/// <summary>Joueurs fictifs : de faux inscrits qui permettent de remplir un tournoi pour une démonstration.</summary>
public interface IFictionalPlayerService
{
    /// <summary>Crée un joueur fictif par pseudo et l'inscrit avec le seed suivant. Renvoie la liste des inscrits.</summary>
    Task<IReadOnlyList<TournamentPlayerResponse>> AddAsync(
        int tournamentId,
        IReadOnlyList<string?>? pseudos,
        CancellationToken cancellationToken);

    /// <summary>
    /// Propose `count` pseudos libres sur tout le site (aucun compte ne les utilise), dans un ordre aléatoire.
    /// Le pseudo étant unique, un nom pris par un autre tournoi n'est jamais proposé.
    /// </summary>
    Task<IReadOnlyList<string>> SuggestAsync(int count, CancellationToken cancellationToken);

    /// <summary>Retire un joueur fictif avant le lancement ; les seeds suivants sont renumérotés.</summary>
    Task RemoveAsync(int tournamentId, int userId, CancellationToken cancellationToken);
}

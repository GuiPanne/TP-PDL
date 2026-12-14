namespace LaTournante.Api.DTOs.Tournaments;

/// <summary>Pseudos des joueurs fictifs à ajouter (un par place). Les erreurs visent « Pseudos[i] ».</summary>
public sealed class FictionalPlayersRequest
{
    public List<string?>? Pseudos { get; init; }
}

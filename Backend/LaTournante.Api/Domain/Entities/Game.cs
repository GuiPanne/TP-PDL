namespace LaTournante.Api.Domain.Entities;

/// <summary>Jeu vidéo d'un tournoi (table jeu) : la liste proposée à la création.</summary>
public class Game
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

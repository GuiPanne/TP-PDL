namespace LaTournante.Api.Domain.Entities;

/// <summary>Compte utilisateur (table utilisateur) : joueur d'un tournoi et, pour les connexions, titulaire d'un compte.</summary>
public class User
{
    public int Id { get; set; }
    public string? Pseudo { get; set; }
    public string? Email { get; set; }
    /// <summary>Hash bcrypt du mot de passe : jamais le mot de passe lui-même.</summary>
    public string? PasswordHash { get; set; }
    public bool IsAdmin { get; set; }
    /// <summary>Joueur invité (est_invite) : il n'a pas de compte et ne peut pas se connecter.</summary>
    public bool IsGuest { get; set; }
}

public class TournamentGroup
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int QualifiedPlayerCount { get; set; }
    public int TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public ICollection<GroupPlayer> Players { get; set; } = [];
    public ICollection<TournamentMatch> Matches { get; set; } = [];
}

public class GroupPlayer
{
    public int UserId { get; set; }
    public int GroupId { get; set; }
    public TournamentGroup Group { get; set; } = null!;
}

public class TournamentBracket
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public ICollection<BracketMatch> Matches { get; set; } = [];
}

public class TournamentMatch
{
    public int Id { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public bool? PlayerOneWon { get; set; }
    public bool? PlayerTwoWon { get; set; }
    public int? GroupId { get; set; }
    public TournamentGroup? Group { get; set; }
    public int? GroupRound { get; set; }
    public int? GroupPosition { get; set; }
    public bool IsConditional { get; set; }
    public bool IsBye { get; set; }
    public ICollection<MatchPlayer> Players { get; set; } = [];
}

public class MatchPlayer
{
    public int UserId { get; set; }
    public int MatchId { get; set; }
    public int Slot { get; set; }
    public int? Score { get; set; }
    public TournamentMatch Match { get; set; } = null!;
}

public class BracketMatch
{
    public int MatchId { get; set; }
    public TournamentMatch Match { get; set; } = null!;
    public int BracketId { get; set; }
    public TournamentBracket Bracket { get; set; } = null!;
    public int Round { get; set; }
    public int Position { get; set; }
}

public class WinnerRoute
{
    public int SourceMatchId { get; set; }
    public TournamentMatch Source { get; set; } = null!;
    public int TargetMatchId { get; set; }
    public TournamentMatch Target { get; set; } = null!;
    public string Slot { get; set; } = string.Empty;
}

public class LoserRoute
{
    public int SourceMatchId { get; set; }
    public TournamentMatch Source { get; set; } = null!;
    public int TargetMatchId { get; set; }
    public TournamentMatch Target { get; set; } = null!;
    public string Slot { get; set; } = string.Empty;
}

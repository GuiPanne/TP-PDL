namespace LaTournante.Api.DTOs.Auth;

/// <summary>Propriétés nullables : les messages d'erreur sont produits par AuthValidator, en français.</summary>
public sealed class RegisterRequest
{
    public string? Pseudo { get; init; }
    public string? Email { get; init; }
    public string? Password { get; init; }
}

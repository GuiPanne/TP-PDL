namespace LaTournante.Api.DTOs.Auth;

public sealed record UserResponse(int Id, string Pseudo, string? Email, bool IsAdmin);

/// <summary>Jeton à renvoyer dans l'en-tête « Authorization: Bearer ... », valable jusqu'à ExpiresAt (UTC).</summary>
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);

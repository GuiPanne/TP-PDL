namespace LaTournante.Api.DTOs.Auth;

public sealed class LoginRequest
{
    public string? Pseudo { get; init; }
    public string? Password { get; init; }
}

using LaTournante.Api.DTOs.Auth;

namespace LaTournante.Api.Services;

public interface IAuthService
{
    /// <summary>Crée un compte non administrateur et le connecte. Lève une AuthException (400 ou 409).</summary>
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    /// <summary>Connecte par pseudo (insensible à la casse) et mot de passe. Lève une AuthException (400 ou 401).</summary>
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    /// <summary>L'utilisateur d'un jeton, ou null si le compte n'existe plus.</summary>
    Task<UserResponse?> GetUserAsync(int userId, CancellationToken cancellationToken);
}

namespace LaTournante.Api.Services;

/// <summary>Erreur d'inscription ou de connexion, renvoyée en ValidationProblemDetails (voir AuthExceptionHandler).</summary>
public sealed class AuthException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    public int StatusCode { get; }

    public AuthException(Dictionary<string, string[]> errors, int statusCode)
        : base("Opération impossible.")
    {
        Errors = errors;
        StatusCode = statusCode;
    }

    public static AuthException Validation(Dictionary<string, string[]> errors) => new(errors, 400);

    public static AuthException Conflict(Dictionary<string, string[]> errors) => new(errors, 409);

    /// <summary>Même message pour un pseudo inconnu et un mauvais mot de passe : on ne révèle pas quels comptes existent.</summary>
    public static AuthException InvalidCredentials() =>
        new(new Dictionary<string, string[]> { ["Credentials"] = ["Pseudo ou mot de passe incorrect."] }, 401);
}

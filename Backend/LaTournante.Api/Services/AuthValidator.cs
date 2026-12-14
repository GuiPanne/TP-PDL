using System.Text;
using System.Text.RegularExpressions;
using LaTournante.Api.DTOs.Auth;

namespace LaTournante.Api.Services;

/// <summary>Règles de l'inscription et de la connexion, identiques à celles du formulaire du front (lib/authForm.js).</summary>
internal static partial class AuthValidator
{
    public const int PseudoMin = 3;
    public const int PseudoMax = 50;
    public const int EmailMax = 50;
    public const int PasswordMin = 8;
    /// <summary>bcrypt ignore tout ce qui dépasse 72 octets : on refuse plutôt que de tronquer en silence.</summary>
    public const int PasswordMaxBytes = 72;

    [GeneratedRegex(@"^[\p{L}\p{N}_.-]+$")]
    private static partial Regex PseudoPattern();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailPattern();

    /// <summary>Renvoie le pseudo (sans espaces autour) et l'e-mail (en minuscules) à enregistrer.</summary>
    public static (string Pseudo, string Email) ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var pseudo = request.Pseudo?.Trim() ?? string.Empty;
        var email = request.Email?.Trim() ?? string.Empty;

        var pseudoError = PseudoError(pseudo);
        if (pseudoError is not null)
        {
            errors["Pseudo"] = [pseudoError];
        }

        if (email.Length == 0)
        {
            errors["Email"] = ["Indique ton e-mail."];
        }
        else if (email.Length > EmailMax)
        {
            errors["Email"] = [$"L'e-mail doit faire au plus {EmailMax} caractères."];
        }
        else if (!EmailPattern().IsMatch(email))
        {
            errors["Email"] = ["Cet e-mail n'a pas l'air valide."];
        }

        var passwordError = ValidatePassword(request.Password);
        if (passwordError is not null)
        {
            errors["Password"] = [passwordError];
        }

        if (errors.Count > 0)
        {
            throw AuthException.Validation(errors);
        }

        return (pseudo, email.ToLowerInvariant());
    }

    /// <summary>À la connexion on ne contrôle que la présence des champs : les règles d'inscription n'ont pas à fuiter.</summary>
    public static string ValidateLogin(LoginRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var pseudo = request.Pseudo?.Trim() ?? string.Empty;

        if (pseudo.Length == 0)
        {
            errors["Pseudo"] = ["Indique ton pseudo."];
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            errors["Password"] = ["Indique ton mot de passe."];
        }

        if (errors.Count > 0)
        {
            throw AuthException.Validation(errors);
        }

        return pseudo;
    }

    /// <summary>Message d'erreur pour un pseudo (déjà sans espaces autour), ou null s'il est valide.</summary>
    public static string? PseudoError(string pseudo)
    {
        if (pseudo.Length == 0)
        {
            return "Choisis un pseudo.";
        }

        if (pseudo.Length < PseudoMin)
        {
            return $"Le pseudo doit faire au moins {PseudoMin} caractères.";
        }

        if (pseudo.Length > PseudoMax)
        {
            return $"Le pseudo doit faire au plus {PseudoMax} caractères.";
        }

        return PseudoPattern().IsMatch(pseudo)
            ? null
            : "Le pseudo ne peut contenir que des lettres, des chiffres, « _ », « - » et « . ».";
    }

    private static string? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "Choisis un mot de passe.";
        }

        if (password.Length < PasswordMin)
        {
            return $"Le mot de passe doit faire au moins {PasswordMin} caractères.";
        }

        if (Encoding.UTF8.GetByteCount(password) > PasswordMaxBytes)
        {
            return $"Le mot de passe est trop long ({PasswordMaxBytes} octets au maximum).";
        }

        return null;
    }
}

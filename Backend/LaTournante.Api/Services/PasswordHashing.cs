using Microsoft.Extensions.Options;

namespace LaTournante.Api.Services;

public sealed class PasswordHashingOptions
{
    /// <summary>Coût bcrypt : chaque point double le temps de calcul (12 ≈ 250 ms).</summary>
    public int WorkFactor { get; set; } = 12;
}

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Faux si le hash est absent ou illisible (par exemple un hash factice du jeu de démonstration).</summary>
    bool Verify(string password, string? hash);

    /// <summary>
    /// Fait le même travail qu'une vraie vérification. À appeler quand le compte n'existe pas,
    /// pour qu'un pseudo inconnu ne se repère pas à sa rapidité de réponse.
    /// </summary>
    void VerifyDummy(string password);
}

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private readonly int _workFactor;
    private readonly string _dummyHash;

    public BcryptPasswordHasher(IOptions<PasswordHashingOptions> options)
    {
        _workFactor = options.Value.WorkFactor;
        _dummyHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"), _workFactor);
    }

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, _workFactor);

    public bool Verify(string password, string? hash)
    {
        if (string.IsNullOrEmpty(hash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception exception) when (exception is BCrypt.Net.SaltParseException or ArgumentException)
        {
            return false;
        }
    }

    public void VerifyDummy(string password) => BCrypt.Net.BCrypt.Verify(password, _dummyHash);
}

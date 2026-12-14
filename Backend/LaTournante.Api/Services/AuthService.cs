using LaTournante.Api.Data;
using LaTournante.Api.Domain.Entities;
using LaTournante.Api.DTOs.Auth;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LaTournante.Api.Services;

public sealed class AuthService(AppDbContext dbContext, IPasswordHasher hasher, ITokenService tokens) : IAuthService
{
    private const string PostgresUniqueViolation = "23505";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var (pseudo, email) = AuthValidator.ValidateRegistration(request);

        var conflicts = new Dictionary<string, string[]>();
        var lowerPseudo = pseudo.ToLower();

        if (await dbContext.Users.AnyAsync(u => u.Pseudo != null && u.Pseudo.ToLower() == lowerPseudo, cancellationToken))
        {
            conflicts["Pseudo"] = ["Ce pseudo est déjà utilisé."];
        }

        if (await dbContext.Users.AnyAsync(u => u.Email != null && u.Email.ToLower() == email, cancellationToken))
        {
            conflicts["Email"] = ["Cet e-mail est déjà utilisé."];
        }

        if (conflicts.Count > 0)
        {
            throw AuthException.Conflict(conflicts);
        }

        var user = new User
        {
            Pseudo = pseudo,
            Email = email,
            PasswordHash = hasher.Hash(request.Password!),
            IsAdmin = false,
            IsGuest = false
        };
        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresUniqueViolation })
        {
            // Deux inscriptions simultanées avec le même pseudo ou e-mail : l'index unique de la base tranche.
            throw AuthException.Conflict(new Dictionary<string, string[]>
            {
                ["Pseudo"] = ["Ce pseudo ou cet e-mail est déjà utilisé."]
            });
        }

        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var pseudo = AuthValidator.ValidateLogin(request);
        var password = request.Password!;
        var lowerPseudo = pseudo.ToLower();

        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Pseudo != null && u.Pseudo.ToLower() == lowerPseudo, cancellationToken);

        // Un invité n'a pas de compte : il est traité comme un pseudo inconnu.
        if (user is null || user.IsGuest)
        {
            hasher.VerifyDummy(password);
            throw AuthException.InvalidCredentials();
        }

        if (!hasher.Verify(password, user.PasswordHash))
        {
            throw AuthException.InvalidCredentials();
        }

        return CreateResponse(user);
    }

    public async Task<UserResponse?> GetUserAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        return user is null || user.IsGuest ? null : ToResponse(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var token = tokens.Create(user);
        return new AuthResponse(token.Value, token.ExpiresAt, ToResponse(user));
    }

    private static UserResponse ToResponse(User user) =>
        new(user.Id, user.Pseudo ?? string.Empty, user.Email, user.IsAdmin);
}

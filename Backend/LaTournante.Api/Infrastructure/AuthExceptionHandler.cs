using LaTournante.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Infrastructure;

/// <summary>Transforme une AuthException en réponse 400, 401 ou 409, au même format que les erreurs de tournoi.</summary>
public sealed class AuthExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not AuthException authException)
        {
            return false;
        }

        httpContext.Response.StatusCode = authException.StatusCode;

        var problem = new ValidationProblemDetails(authException.Errors)
        {
            Status = authException.StatusCode,
            Title = authException.StatusCode switch
            {
                401 => "Identifiants invalides.",
                409 => "Ce compte existe déjà.",
                _ => "La demande est invalide."
            }
        };

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        return true;
    }
}

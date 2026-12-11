using LaTournante.Api.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LaTournante.Api.Infrastructure;

public sealed class TournamentExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not TournamentException tournamentException)
        {
            return false;
        }

        httpContext.Response.StatusCode = tournamentException.StatusCode;

        var problem = new ValidationProblemDetails(tournamentException.Errors)
        {
            Status = tournamentException.StatusCode,
            Detail = string.Join(" ", tournamentException.Errors.Values.SelectMany(messages => messages).Distinct())
        };

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });

        return true;
    }
}

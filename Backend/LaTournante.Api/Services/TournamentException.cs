namespace LaTournante.Api.Services;

public sealed class TournamentException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    public int StatusCode { get; }

    public TournamentException(Dictionary<string, string[]> errors, int statusCode = 400)
        : base("Opération impossible.")
    {
        Errors = errors;
        StatusCode = statusCode;
    }

    public static TournamentException For(string field, string message, int statusCode = 400)
    {
        var errors = new Dictionary<string, string[]>
        {
            [field] = [message]
        };

        return new TournamentException(errors, statusCode);
    }

    public static TournamentException Conflict(string message)
    {
        return For("Tournament", message, 409);
    }
}

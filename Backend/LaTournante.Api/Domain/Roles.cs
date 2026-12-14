namespace LaTournante.Api.Domain;

/// <summary>Rôles portés par le jeton de connexion (claim « role »).</summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string User = "user";
}

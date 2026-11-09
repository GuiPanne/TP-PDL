namespace LaTournante.Api.Services;

/// <summary>Pseudos crédibles proposés pour les joueurs fictifs, puis « Joueur_1 », « Joueur_2 »… une fois la liste épuisée.</summary>
internal static class FictionalNames
{
    public static readonly IReadOnlyList<string> Names =
    [
        "NovaStrike", "Kaori", "Zeph", "Lumen", "Orion", "Tidalwave", "Vexa", "Bolt", "Cinder", "Pixel",
        "Ryu42", "Maeva_", "Nyx", "Kairos", "Solstice", "Raven", "Echo", "Blaze", "Frostbyte", "Nebula",
        "Quasar", "Shadowfox", "Talon", "Vortex", "Zenith", "Aurora", "Jinx", "Mirage", "Onyx", "Phantom",
        "Rogue", "Sable", "Tempest", "Umbra", "Valkyr", "Wraith", "Yuki", "Zorro", "Ember", "Glitch",
    ];

    public static string Numbered(int n) => $"Joueur_{n}";
}

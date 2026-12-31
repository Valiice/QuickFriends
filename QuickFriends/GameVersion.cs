namespace QuickFriends;

internal static class GameVersion
{
    public const string Tested = "2026.11.25.0000.0000";

    public static string Current { get; } =
        Services.DataManager.GameData.Repositories.TryGetValue("ffxiv", out var game) ? game.Version : "unknown";

    public static bool IsTested => Current == Tested;
}

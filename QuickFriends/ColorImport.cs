using System.Numerics;
using Dalamud.Bindings.ImGui;
using QuickFriends.Core;

namespace QuickFriends;

internal static class ColorImport
{
    private const string SimpleTweaksFile = "SimpleTweaksPlugin/ChatTweaks@ChatNameColours.json";

    public static string Run(Configuration config, FriendStore store)
    {
        var path = Path.Combine(Services.PluginInterface.ConfigDirectory.Parent!.FullName, SimpleTweaksFile);
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Diagnostics.Event($"color import: {e.Message}");
            return "No Simple Tweaks name colors found.";
        }

        var imported = 0;
        foreach (var color in SimpleTweaksColors.Read(json))
        {
            var friend = store.All.FirstOrDefault(f => f.Name == color.Name && f.HomeWorld == color.World);
            if (friend is null || config.Colors.ContainsKey(friend.ContentId))
                continue;
            config.Colors[friend.ContentId] = ImGui.ColorConvertFloat4ToU32(new Vector4(color.Red, color.Green, color.Blue, 1));
            imported++;
        }

        if (imported == 0)
            return "No new colors for your friends in Simple Tweaks.";
        config.Save();
        store.NotesOrColorsChanged();
        return $"Imported {imported} {(imported == 1 ? "color" : "colors")}.";
    }
}

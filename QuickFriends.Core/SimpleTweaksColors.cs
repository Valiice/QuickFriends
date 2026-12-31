using System.Text.Json;

namespace QuickFriends.Core;

public readonly record struct ImportedColor(string Name, string World, float Red, float Green, float Blue);

public static class SimpleTweaksColors
{
    public static IReadOnlyList<ImportedColor> Read(string json)
    {
        var colors = new List<ImportedColor>();
        try
        {
            foreach (var entry in JsonSerializer.Deserialize<Settings>(json)?.ForcedColours ?? [])
            {
                if (entry is { PlayerName: { } name, WorldName: { } world, Color: { } color })
                    colors.Add(new ImportedColor(name, world, color.X, color.Y, color.Z));
            }
        }
        catch (JsonException)
        {
            return [];
        }

        return colors;
    }

    private sealed record Settings(Entry[]? ForcedColours);

    private sealed record Entry(string? PlayerName, string? WorldName, Rgb? Color);

    private sealed record Rgb(float X, float Y, float Z);
}

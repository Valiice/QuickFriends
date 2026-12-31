using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace QuickFriends.Windows;

internal sealed class LocationCombo(IReadOnlyList<Region> regions)
{
    private const float RegionWidth = 170;

    private readonly CachedText<(int Count, ushort First)> summary = new(chosen => chosen.Count switch
    {
        0 => "Anywhere",
        1 => regions.SelectMany(region => region.Places).First(place => place.Id == chosen.First).Name,
        _ => $"{chosen.Count} places",
    });

    public void Draw(HashSet<ushort> chosen, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var combo = ImRaii.Combo("##location", this.summary.For((chosen.Count, Only(chosen))), ImGuiComboFlags.HeightLargest);
        if (!combo)
            return;

        foreach (var region in regions)
        {
            using var id = ImRaii.PushId(region.Name);
            var all = region.Places.All(place => chosen.Contains(place.Id));
            if (Theme.Checkbox($"{region.Name}##all", ref all))
            {
                foreach (var place in region.Places)
                    Set(chosen, place.Id, all);
            }

            ImGui.SameLine(RegionWidth * ImGuiHelpers.GlobalScale);
            foreach (var place in region.Places)
            {
                if (place.Name.Length == 0)
                    continue;
                var on = chosen.Contains(place.Id);
                if (Theme.Checkbox(place.Name, ref on))
                    Set(chosen, place.Id, on);
                ImGui.SameLine();
            }

            ImGui.NewLine();
        }
    }

    private static ushort Only(HashSet<ushort> chosen)
    {
        if (chosen.Count == 1)
        {
            foreach (var place in chosen)
                return place;
        }

        return 0;
    }

    private static void Set(HashSet<ushort> chosen, ushort place, bool on)
    {
        if (on)
            chosen.Add(place);
        else
            chosen.Remove(place);
    }
}

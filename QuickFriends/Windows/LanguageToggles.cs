using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace QuickFriends.Windows;

internal static class LanguageToggles
{
    public static readonly (string Letter, string Name, byte Mask)[] All = [("J", "Japanese", 1), ("E", "English", 2), ("D", "German", 4), ("F", "French", 8)];

    public const float Gap = 2;

    public static byte? Draw(string id, byte chosen, string hint)
    {
        byte? result = null;
        ImGui.PushID(id);
        for (var i = 0; i < All.Length; i++)
        {
            if (i > 0)
                ImGui.SameLine(0, Gap * ImGuiHelpers.GlobalScale);
            var (letter, name, mask) = All[i];
            if (Theme.Toggle(letter, (chosen & mask) != 0, ImGui.GetFrameHeight()))
                result = (byte)(chosen ^ mask);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip($"{name}. {hint}");
        }

        ImGui.PopID();
        return result;
    }
}

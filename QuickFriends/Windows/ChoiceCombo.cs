using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace QuickFriends.Windows;

internal sealed class ChoiceCombo
{
    private const float ColumnWidth = 180;

    private readonly string id;
    private readonly IReadOnlyList<Choice> choices;
    private readonly int columns;
    private readonly CachedText<ulong> summary;

    public ChoiceCombo(string id, string nothing, string many, IReadOnlyList<Choice> choices, int columns = 1)
    {
        this.id = id;
        this.choices = choices;
        this.columns = columns;
        this.summary = new CachedText<ulong>(chosen => ulong.PopCount(chosen) switch
        {
            0 => nothing,
            1 => choices.First(choice => choice.Bit == chosen).Name,
            var count => $"{count} {many}",
        });
    }

    public ulong Draw(ulong chosen, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var combo = ImRaii.Combo(this.id, this.summary.For(chosen), ImGuiComboFlags.HeightLargest);
        if (!combo)
            return chosen;

        var left = ImGui.GetCursorPosX();
        for (var i = 0; i < this.choices.Count; i++)
        {
            var column = i % this.columns;
            if (column > 0)
                ImGui.SameLine(left + (column * ColumnWidth * ImGuiHelpers.GlobalScale));
            var choice = this.choices[i];
            Theme.GameIcon(choice.Icon);
            ImGui.SameLine();
            var on = (chosen & choice.Bit) != 0;
            if (Theme.Checkbox(choice.Name, ref on))
                chosen ^= choice.Bit;
        }

        return chosen;
    }
}

using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class PartyTab(PartyStore store, RowMenu menu)
{
    private const int FullParty = 8;
    private static readonly string Gear = FontAwesomeIcon.ListOl.ToIconString();
    private static readonly string Log = FontAwesomeIcon.CommentDots.ToIconString();
    private static readonly (PartyCommand Command, string Label, string Hint)[] Commands =
    [
        (PartyCommand.Sort, "Sort", "Sort members into the order set under Party List Sorting in Character Configuration"),
        (PartyCommand.Convert, "Convert to in-world", "Turn a cross-world party into an in-world party. Everyone has to be in the same area."),
        (PartyCommand.Leave, "Leave", "Leave the party. The game asks to confirm."),
        (PartyCommand.Disband, "Disband", "Disband the party. The game asks to confirm."),
    ];

    private readonly PersonTable table = new("party", PersonTable.PartyButtons, showGroup: false, showLevel: true, GameActions.Run, member => menu.Open(PersonList.Party, member.ContentId));
    private readonly CachedText<PartyState> titleText = new(state => $"{(state.Members < 2 ? "Solo" : state.IsCrossWorld ? "Cross-world party" : "Party")}   {state.Members}/{FullParty}");
    private readonly CachedText<int> bonusText = new(percent => $"Party bonus +{percent}%");

    public void Draw()
    {
        store.Update();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Bright, this.titleText.For(store.State));
        ImGui.SameLine();
        ImGui.TextColored(store.Bonus.Percent > 0 ? Theme.Green : Theme.Muted, this.bonusText.For(store.Bonus.Percent));
        ImGui.TextColored(Theme.Muted, store.Bonus.Roles);

        ImGui.Spacing();
        var footer = Theme.FooterHeight;
        this.table.Draw(store.Members, Math.Max(ImGui.GetContentRegionAvail().Y - footer, footer));
        ImGui.Spacing();
        this.DrawCommands();
    }

    private void DrawCommands()
    {
        foreach (var (command, label, hint) in Commands)
        {
            ImGui.BeginDisabled((store.State.Commands & command) == 0);
            if (command is PartyCommand.Leave or PartyCommand.Disband ? Theme.DangerButton(label) : ImGui.Button(label))
                PartyControl.Run(command);
            ImGui.EndDisabled();
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip(hint);
            ImGui.SameLine();
        }

        if (Theme.IconTextButton(Gear, "List settings", "Open the game's party list settings"))
            PartyControl.OpenListSettings();
        ImGui.SameLine();
        if (Theme.IconTextButton(Log, "Log settings", "Open the game's chat log settings"))
            PartyControl.OpenLogSettings();
    }
}

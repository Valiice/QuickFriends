using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Textures;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class PersonTable(string id, PersonTable.Slot[] slots, bool showGroup, bool showLevel, Action<PersonAction, PersonRow> run, Action<PersonRow> openMenu, bool editable = false, Func<PersonRow, bool>? isChecking = null)
{
    public static readonly string[] GroupSymbols = ["", "★", "●", "▲", "♦", "♥", "♠", "♣"];

    private const uint FirstJobIcon = 62000;
    private const float GroupWidth = 18;
    private const float JobWidth = 26;
    private const float JobAndLevelWidth = 60;
    private const float CompanyWidth = 88;
    private const float LanguageWidth = 52;
    private const float FlowerGap = 3;
    private const float OfflineAlpha = 0.5f;

    private static readonly Slot Tell = new((PersonAction.Tell, FontAwesomeIcon.Comment.ToIconString(), "Write a tell"));
    private static readonly Slot Plate = new((PersonAction.Plate, FontAwesomeIcon.IdCard.ToIconString(), "Adventurer plate"));
    private static readonly Slot SearchInfo = new((PersonAction.SearchInfo, FontAwesomeIcon.Info.ToIconString(), "Search info"));

    private static readonly Slot Invite = new(
        (PersonAction.Invite, FontAwesomeIcon.UserPlus.ToIconString(), "Invite to party"),
        (PersonAction.PartyFinder, FontAwesomeIcon.Users.ToIconString(), "Open their Party Finder listing"));

    public static readonly Slot[] FriendButtons =
    [
        new((PersonAction.Estate, FontAwesomeIcon.Home.ToIconString(), "Teleport to their estate")),
        Invite,
        Tell,
        Plate,
        SearchInfo,
        new((PersonAction.Recheck, FontAwesomeIcon.Sync.ToIconString(), "Check their status now")),
    ];

    public static readonly Slot[] PartyButtons =
    [
        new((PersonAction.MoveUp, FontAwesomeIcon.ArrowUp.ToIconString(), "Move up")),
        new((PersonAction.MoveDown, FontAwesomeIcon.ArrowDown.ToIconString(), "Move down")),
        Tell,
        Plate,
        SearchInfo,
        new((PersonAction.Promote, FontAwesomeIcon.Crown.ToIconString(), "Make party leader")),
        new((PersonAction.Kick, FontAwesomeIcon.UserTimes.ToIconString(), "Kick from party")),
    ];

    public static readonly Slot[] SearchButtons = [Invite, Tell, Plate, SearchInfo];

    private static readonly string Flower = SeIconChar.CrossWorld.ToIconString();
    private const string MenuHint = "Click for more options.";
    private const string EditHint = "Click for note, color and Lodestone.\nRight click for more options.";

    private bool scrolls;

    public PersonRow? Clicked { get; private set; }

    public void Draw(IReadOnlyList<PersonRow> people, float height)
    {
        this.Clicked = null;
        using var area = new Theme.ScrollMargin(this.scrolls);
        using var table = ImRaii.Table(id, showGroup ? 7 : 6, ImGuiTableFlags.ScrollY | ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.PadOuterX, new Vector2(area.Width, height));
        if (!table)
            return;

        this.scrolls = ImGui.GetScrollMaxY() > 0;
        var scale = ImGuiHelpers.GlobalScale;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var buttons = ((ImGui.GetFrameHeight() + gap) * slots.Length) - gap;
        ImGui.TableSetupScrollFreeze(0, 1);
        if (showGroup)
            ImGui.TableSetupColumn("##group", ImGuiTableColumnFlags.WidthFixed, GroupWidth * scale);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGui.TableSetupColumn("Job", ImGuiTableColumnFlags.WidthFixed, (showLevel ? JobAndLevelWidth : JobWidth) * scale);
        ImGui.TableSetupColumn("Location", ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn("Company", ImGuiTableColumnFlags.WidthFixed, CompanyWidth * scale);
        ImGui.TableSetupColumn("Lang", ImGuiTableColumnFlags.WidthFixed, LanguageWidth * scale);
        ImGui.TableSetupColumn("##buttons", ImGuiTableColumnFlags.WidthFixed, buttons);
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.Muted);
        ImGui.TableHeadersRow();
        ImGui.PopStyleColor();

        var clipper = new ImGuiListClipper();
        clipper.Begin(people.Count);
        while (clipper.Step())
        {
            for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
            {
                using var row = new Theme.RowId(i);
                this.DrawRow(people[i]);
            }
        }

        clipper.End();
    }

    public static void DrawIcon(uint icon)
    {
        if (icon != 0)
            ImGui.Image(Services.TextureProvider.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrEmpty().Handle, new Vector2(ImGui.GetFrameHeight()));
    }

    private static void DrawLanguages(PersonRow person)
    {
        ImGui.AlignTextToFramePadding();
        for (var i = 0; i < LanguageToggles.All.Length; i++)
        {
            if (i > 0)
                ImGui.SameLine(0, LanguageToggles.Gap * ImGuiHelpers.GlobalScale);
            var (letter, _, mask) = LanguageToggles.All[i];
            var color = person.ClientLanguage == i ? Theme.Blue : (person.Languages & mask) != 0 ? Theme.Bright : Theme.Muted with { W = 0.4f };
            ImGui.TextColored(color, letter);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Languages they speak. Blue is the language of their game.");
        }
    }

    private void DrawButtons(PersonRow person)
    {
        for (var slot = 0; slot < slots.Length; slot++)
        {
            if (slot > 0)
                ImGui.SameLine();
            if (!this.DrawSlot(person, slots[slot]))
                ImGui.Dummy(new Vector2(ImGui.GetFrameHeight()));
        }
    }

    private bool DrawSlot(PersonRow person, Slot slot)
    {
        foreach (var (action, icon, hint) in slot.Choices)
        {
            if ((person.Actions & action) == 0)
                continue;
            if (Theme.HeaderButton(icon, hint))
                run(action, person);
            return true;
        }

        return false;
    }

    private void DrawRow(PersonRow person)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        this.DrawClickArea(person);
        if (showGroup)
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Muted, GroupSymbols[person.Group]);
            ImGui.TableNextColumn();
        }

        this.DrawName(person);

        ImGui.TableNextColumn();
        DrawIcon(person.Job == 0 ? 0 : FirstJobIcon + person.Job);
        if (showLevel)
        {
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Bright, person.Level);
        }

        ImGui.TableNextColumn();
        this.DrawPlace(person);

        ImGui.TableNextColumn();
        DrawIcon(person.CompanyIcon);
        if (person.CompanyIcon != 0)
            ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, person.FreeCompany);

        ImGui.TableNextColumn();
        DrawLanguages(person);

        ImGui.TableNextColumn();
        this.DrawButtons(person);
    }

    private void DrawPlace(PersonRow person)
    {
        ImGui.AlignTextToFramePadding();
        if (isChecking?.Invoke(person) == true)
        {
            ImGui.TextColored(Theme.Blue, "Checking...");
            return;
        }

        if (person.OnOtherWorld)
        {
            ImGui.TextColored(Theme.Violet, Flower);
            ImGui.SameLine(0, FlowerGap * ImGuiHelpers.GlobalScale);
        }

        ImGui.TextColored(person.Online ? Theme.Bright : Theme.Muted, person.Place);
    }

    private void DrawClickArea(PersonRow person)
    {
        var start = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable("##row", false, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0, ImGui.GetFrameHeight()));
        // Pressing the button closes a menu that is still open, so only the release can open the next one.
        var rightClicked = ImGui.IsMouseReleased(ImGuiMouseButton.Right) && ImGui.IsItemHovered();
        ImGui.SetCursorPos(start);
        if (clicked && editable)
            this.Clicked = person;
        else if (clicked || rightClicked)
            openMenu(person);
    }

    private void DrawName(PersonRow person)
    {
        DrawIcon(person.StatusIcon);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        var color = person.Color is { } own ? ImGui.ColorConvertU32ToFloat4(own) : Theme.Bright;
        ImGui.TextColored(person.Online ? color : color with { W = OfflineAlpha }, person.Name);
        if (!ImGui.IsItemHovered())
            return;

        using (ImRaii.Tooltip())
        {
            ImGui.TextColored(Theme.Muted, person.HomeWorld);
            if (person.Note.Length > 0)
                ImGui.TextUnformatted(person.Note);
            ImGui.TextColored(Theme.Muted, editable ? EditHint : MenuHint);
        }
    }

    public sealed class Slot(params (PersonAction Action, string Icon, string Hint)[] choices)
    {
        public (PersonAction Action, string Icon, string Hint)[] Choices { get; } = choices;
    }
}

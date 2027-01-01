using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class PersonTable(string id, PersonTable.Slot[] slots, Action<PersonAction, PersonRow> run, Action<PersonRow> openMenu, bool areFriends = false, Func<PersonRow, bool>? isChecking = null)
{
    public static readonly string[] GroupSymbols = ["", "★", "●", "▲", "♦", "♥", "♠", "♣"];

    private const uint FirstJobIcon = 62000;
    private const int SlotCount = 7;
    private const float GroupWidth = 18;
    private const float JobWidth = 60;
    private const float CompanyWidth = 88;
    private const float LanguageWidth = 52;
    private const float FlowerGap = 3;
    private const float OfflineAlpha = 0.5f;

    private static readonly Slot Nothing = new();
    private static readonly Slot Tell = new((PersonAction.Tell, FontAwesomeIcon.Comment.ToIconString(), "Write a tell"));
    private static readonly Slot Plate = new((PersonAction.Plate, FontAwesomeIcon.IdCard.ToIconString(), "Adventurer plate"));
    private static readonly Slot SearchInfo = new((PersonAction.SearchInfo, FontAwesomeIcon.Info.ToIconString(), "Search info"));

    private static readonly Slot Invite = new(
        (PersonAction.Invite, FontAwesomeIcon.UserPlus.ToIconString(), "Invite to party"),
        (PersonAction.PartyFinder, FontAwesomeIcon.Users.ToIconString(), "Open their Party Finder listing"));

    public static readonly Slot[] FriendButtons =
    [
        new(
            (PersonAction.Estate, FontAwesomeIcon.Home.ToIconString(), "Teleport to their estate"),
            (PersonAction.Answer, FontAwesomeIcon.UserCheck.ToIconString(), "Accept or decline their friend request")),
        Invite,
        Tell,
        Plate,
        SearchInfo,
        Nothing,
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

    public static readonly Slot[] SearchButtons = [Nothing, Invite, Tell, Plate, SearchInfo];

    private static readonly string Flower = SeIconChar.CrossWorld.ToIconString();
    private const string MenuHint = "Click for more options.";
    private const string AnswerHint = "Click to accept or decline.";
    private const string EditHint = "Click for note, color and Lodestone.\nRight click for more options.";

    private readonly CachedText<long> seenText = new(seen => $"Last seen by QuickFriends: {DateTimeOffset.FromUnixTimeSeconds(seen).LocalDateTime:g}");
    private bool scrolls;
    private bool canAct;

    public PersonRow? Clicked { get; private set; }

    public void Draw(IReadOnlyList<PersonRow> people, float height, string whenEmpty = "", bool canAct = true)
    {
        this.canAct = canAct;
        this.Clicked = null;
        using var area = new Theme.ScrollMargin(this.scrolls);
        if (people.Count == 0)
        {
            var room = new Vector2(area.Width, height) - ImGui.CalcTextSize(whenEmpty);
            ImGui.GetWindowDrawList().AddText(ImGui.GetCursorScreenPos() + (room / 2), ImGui.GetColorU32(Theme.Muted), whenEmpty);
        }

        using var table = ImRaii.Table(id, 6, ImGuiTableFlags.ScrollY | ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.PadOuterX, new Vector2(area.Width, height));
        if (!table)
            return;

        this.scrolls = ImGui.GetScrollMaxY() > 0;
        var scale = ImGuiHelpers.GlobalScale;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var buttons = ((ImGui.GetFrameHeight() + gap) * SlotCount) - gap;
        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn("Job", ImGuiTableColumnFlags.WidthFixed, JobWidth * scale);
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
        using var off = this.canAct ? null : ImRaii.Disabled();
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
            {
                if (action == PersonAction.Answer)
                    this.Clicked = person;
                else
                    run(action, person);
            }

            return true;
        }

        return false;
    }

    private void DrawRow(PersonRow person)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        this.DrawClickArea(person);
        if (areFriends)
            DrawGroup(person.Group);
        this.DrawName(person);

        ImGui.TableNextColumn();
        Theme.GameIcon(person.Job == 0 ? 0 : FirstJobIcon + person.Job);
        if (person.Level.Length > 0)
        {
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Bright, person.Level);
        }

        ImGui.TableNextColumn();
        this.DrawPlace(person);

        ImGui.TableNextColumn();
        Theme.GameIcon(person.CompanyIcon);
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

        ImGui.TextColored(person.WantsToBeFriends ? Theme.Amber : person.Online ? Theme.Bright : Theme.Muted, person.LastSeen.Length > 0 ? person.LastSeen : person.Place);
        if (person.SeenAt > 0 && ImGui.IsItemHovered())
            ImGui.SetTooltip(this.seenText.For(person.SeenAt));
    }

    private static bool IsRequest(PersonRow person) => (person.Actions & PersonAction.Answer) != 0;

    private void DrawClickArea(PersonRow person)
    {
        var start = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable("##row", false, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0, ImGui.GetFrameHeight()));
        // Pressing the button closes a menu that is still open, so only the release can open the next one.
        var rightClicked = ImGui.IsMouseReleased(ImGuiMouseButton.Right) && ImGui.IsItemHovered();
        ImGui.SetCursorPos(start);
        if (areFriends && (clicked || (rightClicked && IsRequest(person))))
            this.Clicked = person;
        else if (this.canAct && (clicked || rightClicked))
            openMenu(person);
    }

    private static void DrawGroup(int group)
    {
        var start = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, GroupSymbols[group]);
        ImGui.SameLine(start + (GroupWidth * ImGuiHelpers.GlobalScale));
    }

    private void DrawName(PersonRow person)
    {
        Theme.GameIcon(person.StatusIcon);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        var color = person.Color is { } own ? ImGui.ColorConvertU32ToFloat4(own) : Theme.Bright;
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushClipRect(min, min + new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetFrameHeight()), true);
        ImGui.TextColored(person.Online ? color : color with { W = OfflineAlpha }, person.Name);
        ImGui.PopClipRect();
        if (!ImGui.IsItemHovered())
            return;

        using (ImRaii.Tooltip())
        {
            ImGui.TextColored(Theme.Muted, person.HomeWorld);
            if (person.OldNames.Length > 0)
            {
                ImGui.TextUnformatted("Used to be called");
                ImGui.SameLine();
                ImGui.TextUnformatted(person.OldNames);
            }

            if (person.Note.Length > 0)
                ImGui.TextUnformatted(person.Note);
            ImGui.TextColored(Theme.Muted, !areFriends ? MenuHint : IsRequest(person) ? AnswerHint : EditHint);
        }
    }

    public sealed class Slot(params (PersonAction Action, string Icon, string Hint)[] choices)
    {
        public (PersonAction Action, string Icon, string Hint)[] Choices { get; } = choices;
    }
}

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class FriendsTab(Configuration config, FriendStore store, Func<PageLoader?> loader, Func<StatusChecker?> checker, Action showGameList, RowMenu menu)
{
    private const int MaxSearchLength = 40;
    private const float SearchWidth = 180;
    private const float ComboWidth = 120;
    private const float BarWidth = 160;

    private static readonly string Reload = FontAwesomeIcon.Sync.ToIconString();
    private static readonly string GameList = FontAwesomeIcon.AddressBook.ToIconString();
    private static readonly string[] GroupNames = ["No group", .. PersonTable.GroupSymbols.Skip(1)];
    private static readonly string[] SortNames =
        ["Oldest", "Newest", "Name", "Home world", "Current world", "Location", "Company", "Job", "Group", "Color"];

    private readonly PersonTable table = new("friends", PersonTable.FriendButtons, (action, friend) => Run(checker(), action, friend), friend => menu.Open(PersonList.Friends, friend.ContentId), areFriends: true, friend => checker()?.Schedule.IsAsking(friend.ContentId) == true);
    private readonly FriendEditor editor = new(config, store);
    private readonly RequestPrompt request = new(friend => menu.Open(PersonList.Friends, friend.ContentId));
    private readonly CachedText<(int Friends, long Milliseconds)> loadedText = new(k => StatusText.Loaded(k.Friends, k.Milliseconds));
    private readonly CachedText<(int Done, int Total, int SecondsLeft, bool IsSlow)> progressText = new(k => StatusText.Progress(k.Done, k.Total, k.SecondsLeft, k.IsSlow));
    private readonly CachedText<(int Total, int Unanswered)> finishedText = new(k => StatusText.Finished(k.Total, k.Unanswered));

    private bool outdated;

    public bool EditFirst { get; set; }

    public void SaveEdits() => this.editor.Save();

    public void ReloadSoon() => this.outdated = true;

    public void Refresh()
    {
        // Asking for the list empties the game's own copy, so read that first.
        store.Update();
        PageLoader.Refresh();
        this.outdated = false;
    }

    public void Draw()
    {
        store.Update();
        var inDuty = GameActions.IsInCrossWorldDuty;
        if (inDuty)
            this.outdated = true;
        else if (this.outdated && !Services.Condition[ConditionFlag.BetweenAreas])
            this.Refresh();
        this.DrawFilters();
        ImGui.Spacing();
        var footer = Theme.FooterHeight;
        this.table.Draw(store.Visible, Math.Max(ImGui.GetContentRegionAvail().Y - footer, footer), WhenEmpty(store.All.Count, inDuty), canAct: !inDuty);
        ImGui.Spacing();
        this.DrawFooter(inDuty);
        this.DrawEditor();
    }

    private static string WhenEmpty(int friends, bool inDuty)
    {
        if (friends > 0)
            return "Nobody matches your filters.";
        return inDuty ? "The game has no friend list in this duty." : "No friends to show yet.";
    }

    private static void Run(StatusChecker? checks, PersonAction action, PersonRow friend)
    {
        if (action == PersonAction.Recheck && checks is not null && GameVersion.IsTested)
            checks.Ask(friend.ContentId);
        else
            GameActions.Run(action, friend);
    }

    private void DrawEditor()
    {
        if (this.EditFirst && store.Visible.Count > 0)
            this.editor.Open(store.Visible[0]);
        else if (this.table.Clicked is { } friend)
            this.OpenRow(friend);
        this.EditFirst = false;
        this.editor.Draw();
        this.request.Draw();
    }

    private void OpenRow(PersonRow friend)
    {
        if ((friend.Actions & PersonAction.Answer) != 0)
            this.request.Open(friend);
        else
            this.editor.Open(friend);
    }

    private void DrawFilters()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var filter = store.Filter;
        var changed = false;

        var search = filter.Search;
        ImGui.SetNextItemWidth(SearchWidth * scale);
        if (ImGui.InputTextWithHint("##search", "Search names and notes", ref search, MaxSearchLength))
        {
            filter.Search = search;
            changed = true;
        }

        ImGui.SameLine();
        ImGui.SetNextItemWidth(ComboWidth * scale);
        changed |= DrawGroups(filter);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(ComboWidth * scale);
        changed |= DrawSort(filter);

        ImGui.SameLine();
        var onlineFirst = filter.OnlineFirst;
        if (Theme.Checkbox("Online first", ref onlineFirst))
        {
            filter.OnlineFirst = onlineFirst;
            changed = true;
        }

        ImGui.SameLine();
        var groupsFirst = filter.GroupsFirst;
        if (Theme.Checkbox("Groups first", ref groupsFirst))
        {
            filter.GroupsFirst = groupsFirst;
            changed = true;
        }

        if (changed)
            store.FilterChanged();
        ImGui.SameLine();
        if (Theme.HeaderButton(Reload, "Reload the list"))
            PageLoader.Refresh();
        ImGui.SameLine();
        if (Theme.HeaderButton(GameList, "Open the game's friend list, to add, remove or group friends"))
            showGameList();
    }

    private static bool DrawGroups(FriendFilter filter)
    {
        using var combo = ImRaii.Combo("##groups", filter.Groups == FriendFilter.AllGroups ? "All groups" : "Some groups", ImGuiComboFlags.HeightLargest);
        if (!combo)
            return false;

        var groups = filter.Groups;
        var all = groups == FriendFilter.AllGroups;
        if (Theme.Checkbox("All groups", ref all))
            groups = all ? FriendFilter.AllGroups : 0;
        for (var i = 0; i < GroupNames.Length; i++)
        {
            var shown = (groups & (1 << i)) != 0;
            if (Theme.Checkbox(GroupNames[i], ref shown))
                groups ^= 1 << i;
        }

        if (groups == filter.Groups)
            return false;
        filter.Groups = groups;
        return true;
    }

    private static bool DrawSort(FriendFilter filter)
    {
        using var combo = ImRaii.Combo("##sort", SortNames[(int)filter.Sort], ImGuiComboFlags.HeightLargest);
        if (!combo)
            return false;

        for (var i = 0; i < SortNames.Length; i++)
        {
            if (!Theme.Option(SortNames[i], i == (int)filter.Sort))
                continue;
            filter.Sort = (FriendSort)i;
            return true;
        }

        return false;
    }

    private void DrawFooter(bool inDuty)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, this.loadedText.For((store.All.Count, loader()?.Last?.Milliseconds ?? 0)));
        ImGui.SameLine();
        if (inDuty)
        {
            Theme.Pill("not updated in this duty", Theme.Amber, "The game does not share your friend list in a cross-world duty. This is how it looked before, and it loads again when you leave.", ImGui.GetFrameHeight());
            return;
        }

        if (!GameVersion.IsTested)
        {
            Theme.Pill("waiting for an update", Theme.Amber, "Fast loading and checking other worlds are off until QuickFriends is checked against the new game version.", ImGui.GetFrameHeight());
            return;
        }

        if (checker() is not { } checks)
            return;
        var schedule = checks.Schedule;
        if (!schedule.Running)
        {
            using (ImRaii.Disabled(!config.ExtraRequests || !FriendStore.ListReady))
            {
                if (ImGui.Button("Check other worlds"))
                    checks.Start();
            }

            if (!config.ExtraRequests && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("This sends more requests than the game does, and you turned that off in the settings.");
            else if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Checks every friend on another world, unknown ones first and ten every 10 seconds.");
            if (schedule.Total > 0)
            {
                ImGui.SameLine();
                ImGui.TextColored(Theme.Muted, this.finishedText.For((schedule.Total, schedule.Unanswered)));
            }

            return;
        }

        if (ImGui.Button("Stop"))
        {
            checks.Stop();
            return;
        }

        ImGui.SameLine();
        ImGui.TextColored(Theme.Bright, this.progressText.For((schedule.Done, schedule.Total, checks.SecondsLeft, checks.IsSlow)));
        ImGui.SameLine();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (ImGui.GetFrameHeight() / 2));
        Theme.Bar((float)schedule.Done / schedule.Total, Theme.Blue, BarWidth * ImGuiHelpers.GlobalScale);
    }
}

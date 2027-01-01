using Dalamud.Game.ClientState.Keys;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;
using QuickFriends.Core;
using QuickFriends.Windows;

namespace QuickFriends;

public sealed partial class Plugin
{
    private DevBridge CreateDevBridge(RowMenu menu, OnlineStatuses statuses, IReadOnlyList<Release> releases)
    {
        return new DevBridge(
            "QuickFriends",
            () => new
            {
                gameVersion = GameVersion.Current,
                tested = GameVersion.IsTested,
                extraRequests = this.config.ExtraRequests,
                loading = this.loader?.Loading,
                last = this.loader?.Last,
                fellBack = this.loader?.FellBack,
                rememberedCount = this.config.FriendCounts.GetValueOrDefault(Services.PlayerState.ContentId),
                checking = this.checker?.Schedule.Running,
                isChecked = this.checker?.Schedule.Done,
                total = this.checker?.Schedule.Total,
                unanswered = this.checker?.Schedule.Unanswered,
                friends = this.store.All.Count,
                friendRequests = this.store.All.Count(friend => friend.WantsToBeFriends),
                canAnswerRequests = FriendRequests.CanAnswer,
                visible = this.store.Visible.Count,
                fingerprint = this.store.All.Aggregate(0ul, (sum, friend) => sum + friend.ContentId).GetHashCode(),
                actions = this.store.Visible.Select(friend => friend.Actions.ToString()).ToArray(),
                sort = this.store.Filter.Sort.ToString(),
                tab = this.mainWindow.Tab.ToString(),
                party = this.party.State,
                partyBonus = this.party.Bonus,
                partyLevels = this.party.Members.Select(member => member.Level).ToArray(),
                searched = this.search.Started,
                searchTotal = this.search.Total,
                searchLevels = this.search.Results.Select(player => player.Level).ToArray(),
                searchActions = this.search.Results.Select(player => player.Actions.ToString()).ToArray(),
                ownStatusReady = OwnStatus.IsReady,
                crossWorldDuty = GameActions.IsInCrossWorldDuty,
                typing = Hotkey.IsTyping,
                gameListTooltips = NativeList.Tooltips(),
                notes = this.config.Notes.Count,
                colors = this.config.Colors.Count,
                search = this.store.Filter.Search,
                groups = this.store.Filter.Groups,
                onlineFirst = this.store.Filter.OnlineFirst,
                visibleGroups = this.store.Visible.Select(friend => friend.Group).ToArray(),
                withLastSeen = this.store.All.Count(friend => friend.LastSeen.Length > 0),
                withOldNames = this.store.All.Count(friend => friend.OldNames.Length > 0),
                hotkey = this.config.Hotkey.ToString(),
                names = this.store.Visible.Select(friend => friend.Name).ToArray(),
                gameListOpen = this.gameList?.IsOpen,
                replaces = this.config.ReplaceGameList,
                minimized = this.mainWindow.IsMinimized,
                menu = this.gameMenu.Items.Select(item => item.Name).ToArray(),
                windowOpen = this.mainWindow.IsOpen,
                changelogOpen = this.changelogWindow.IsOpen,
                lastSeen = this.config.LastSeenVersion,
                discordDismissed = this.config.DiscordNoticeDismissed,
                trace = Diagnostics.Enabled,
            },
            new Dictionary<string, Action>
            {
                ["refresh"] = () => PageLoader.Refresh(),
                ["extra-on"] = () => this.SetExtraRequests(true),
                ["extra-off"] = () => this.SetExtraRequests(false),
                ["forget-count"] = this.config.FriendCounts.Clear,
                ["background-on"] = () => this.SetBackground(true),
                ["background-off"] = () => this.SetBackground(false),
                ["background-check"] = this.background.Look,
                ["groups-first"] = this.ToggleGroupsFirst,
                ["check"] = () => this.checker?.Start(),
                ["stop"] = () => this.checker?.Stop(),
                ["open"] = this.OpenMain,
                ["close"] = () => this.mainWindow.IsOpen = false,
                ["settings"] = this.mainWindow.ToggleSettings,
                ["minimize"] = this.mainWindow.ToggleMinimized,
                ["fake-request"] = this.FakeRequest,
                ["fake-request-friend"] = this.FakeRequestFromFriend,
                ["friend-list-command"] = () => RunFriendListCommand(clicked: false),
                ["click-notification"] = () => RunFriendListCommand(clicked: true),
                ["edit-first"] = () => this.friends.EditFirst = true,
                ["replace-on"] = () => this.SetReplace(true),
                ["press-friend-list"] = ListReplacer.PressFriendList,
                ["tab-friends"] = () => this.mainWindow.Tab = MainTab.Friends,
                ["tab-party"] = () => this.mainWindow.Tab = MainTab.Party,
                ["tab-search"] = () => this.mainWindow.Tab = MainTab.Search,
                ["search"] = () => this.search.Start(new SearchQuery { Name = "Li", ByLastName = true }, new SearchChoices(statuses).Everywhere),
                ["menu-party"] = () => menu.Open(PersonList.Party, this.party.Members[^1].ContentId),
                ["menu-friend"] = () => menu.Open(PersonList.Friends, this.store.Visible[0].ContentId),
                ["menu-close"] = menu.Close,
                ["party-leave"] = () => PartyControl.Run(PartyCommand.Leave),
                ["party-list-settings"] = PartyControl.OpenListSettings,
                ["party-log-settings"] = PartyControl.OpenLogSettings,
                ["mark-first"] = () => this.MarkFirst("Test note", 0xFF50A0FF),
                ["unmark-first"] = () => this.MarkFirst(null, null),
                ["hotkey-o"] = () => this.SetHotkey(VirtualKey.O),
                ["hotkey-none"] = () => this.SetHotkey(VirtualKey.NO_KEY),
                ["logout"] = () => this.OnLogout(0, 0),
                ["press-party-members"] = ListReplacer.PressPartyMembers,
                ["game-list"] = this.ShowGameList,
                ["replace-off"] = () => this.SetReplace(false),
                ["changelog"] = () => this.changelogWindow.Show(releases),
                ["close-changelog"] = () => this.changelogWindow.IsOpen = false,
                ["discord-reset"] = () => this.config.DiscordNoticeDismissed = false,
                ["trace-on"] = () => Diagnostics.Enabled = true,
                ["trace-off"] = () => Diagnostics.Enabled = false,
            });
    }

    private static unsafe void RunFriendListCommand(bool clicked)
    {
        if (clicked)
            *((byte*)AgentFriendlist.Instance() + ListReplacer.RequestClickedOffset) = 1;
        using var command = new Utf8String("/flist");
        RaptureShellModule.Instance()->ExecuteCommandInner(&command, UIModule.Instance());
    }

    // Nobody in the game's list has this id, so answering it never sends anything.
    private void FakeRequest()
    {
        ((List<PersonRow>)this.store.All).Add(new PersonRow
        {
            ContentId = 1,
            Name = "Example Sender",
            HomeWorld = "Ragnarok",
            Place = "Wants to be your friend",
            WantsToBeFriends = true,
            Actions = PersonAction.Answer | PersonAction.Accept,
        });
        this.store.FilterChanged();
    }

    // A real friend, so the game has a menu for them. Answering sends nothing, the game's own list says they are no request.
    private void FakeRequestFromFriend()
    {
        var friends = (List<PersonRow>)this.store.All;
        var id = this.store.Visible[0].ContentId;
        var index = friends.FindIndex(friend => friend.ContentId == id);
        friends[index] = friends[index] with { Place = "Wants to be your friend", WantsToBeFriends = true, Actions = PersonAction.Answer | PersonAction.Accept };
        this.store.FilterChanged();
    }

    private void SetHotkey(VirtualKey key)
    {
        this.config.Hotkey = key;
        this.config.Save();
        this.hotkey.Set(key);
    }

    private void MarkFirst(string? note, uint? color)
    {
        var id = this.store.Visible[0].ContentId;
        this.config.Notes.Remove(id);
        this.config.Colors.Remove(id);
        if (note is not null)
            this.config.Notes[id] = note;
        if (color is { } own)
            this.config.Colors[id] = own;
        this.store.NotesOrColorsChanged();
    }

    private void SetExtraRequests(bool enabled)
    {
        this.config.ExtraRequests = enabled;
        this.config.Save();
        this.ExtraRequestsChanged();
    }

    private void SetBackground(bool enabled)
    {
        this.config.CheckInBackground = enabled;
        this.config.Save();
        this.background.Restart();
    }

    private void ToggleGroupsFirst()
    {
        this.store.Filter.GroupsFirst = !this.store.Filter.GroupsFirst;
        this.store.FilterChanged();
    }

    private void SetReplace(bool replace)
    {
        this.config.ReplaceGameList = replace;
        this.config.Save();
    }
}

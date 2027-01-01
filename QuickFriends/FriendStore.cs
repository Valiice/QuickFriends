using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;
using CharacterData = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;

namespace QuickFriends;

internal sealed unsafe class FriendStore
{
    // Not named in ClientStructs: 0 from the moment the list is requested until its last page is in.
    private const int ListReadyOffset = 0xC8;
    private const uint FriendshipMask = 0xF0;
    private const uint FriendshipAccepted = 0x10;
    private const uint FriendshipSent = 0x20;
    private const uint FriendshipReceived = 0x30;
    private const int SecondsPerMinute = 60;

    private readonly Configuration config;
    private readonly RowBuilder builder;
    private readonly NameHistory names;
    private readonly ChangeCheck changes = new();
    private readonly List<PersonRow> all = [];
    private readonly List<PersonRow> visible = [];
    private bool filterOutdated = true;
    private byte? requestAtLogout;

    public FriendStore(Configuration config, RowBuilder builder, NameHistory names)
    {
        this.config = config;
        this.builder = builder;
        this.names = names;
        this.Filter = new FriendFilter { Sort = config.Sort, Groups = config.Groups, OnlineFirst = config.OnlineFirst, GroupsFirst = config.GroupsFirst };
    }

    public FriendFilter Filter { get; }

    public IReadOnlyList<PersonRow> All => this.all;

    public IReadOnlyList<PersonRow> Visible => this.visible;

    public static bool ListReady => *((byte*)InfoProxyFriendList.Instance() + ListReadyOffset) != 0;

    public static bool IsGrouped(in CharacterData friend) => (int)friend.Group > 0;

    public static bool IsAccepted(in CharacterData friend) => (friend.ExtraFlags & FriendshipMask) == FriendshipAccepted;

    public static bool IsRequest(in CharacterData friend) => (friend.ExtraFlags & FriendshipMask) == FriendshipReceived;

    public void Update()
    {
        if (this.changes.IsDue() && !GameActions.IsInCrossWorldDuty)
            this.CheckFriends();

        if (!this.filterOutdated)
            return;
        this.filterOutdated = false;
        this.Filter.Apply(this.all, this.visible);
    }

    public void Clear()
    {
        this.all.Clear();
        this.visible.Clear();
        this.changes.Reset();
        this.names.AskAgain();
        // The game keeps the old character's friends in memory until the next one asks for theirs.
        var proxy = InfoProxyFriendList.Instance();
        this.requestAtLogout = proxy == null ? null : proxy->CurrentRequestId;
    }

    public void NotesOrColorsChanged() => this.changes.Reset();

    public void FilterChanged()
    {
        this.filterOutdated = true;
        if (this.config.Sort == this.Filter.Sort && this.config.Groups == this.Filter.Groups && this.config.OnlineFirst == this.Filter.OnlineFirst && this.config.GroupsFirst == this.Filter.GroupsFirst)
            return;
        this.config.Sort = this.Filter.Sort;
        this.config.Groups = this.Filter.Groups;
        this.config.OnlineFirst = this.Filter.OnlineFirst;
        this.config.GroupsFirst = this.Filter.GroupsFirst;
        this.config.Save();
    }

    private void CheckFriends()
    {
        var proxy = InfoProxyFriendList.Instance();
        if (proxy == null || !Services.PlayerState.IsLoaded || (GameVersion.IsTested && !ListReady) || proxy->CurrentRequestId == this.requestAtLogout)
            return;

        this.requestAtLogout = null;
        var friends = proxy->CharDataSpan;
        // After a cross-world duty the game's copy stays empty until the list is asked for again.
        if (friends.Length == 0 && this.all.Count > 1)
            return;
        var here = Surroundings.Now();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var lastSeenText = this.config.ShowLastSeen ? now / SecondsPerMinute : 0;
        if (!this.changes.HasChanged(friends, HashCode.Combine(here, RowBuilder.LevelsHash(&proxy->InfoProxyCommonList, friends.Length), lastSeenText, this.names.Version)))
            return;
        this.names.Load();

        this.filterOutdated = true;
        this.all.Clear();
        for (var i = 0; i < friends.Length; i++)
            this.all.Add(this.ToRow(friends[i], RowBuilder.Level(&proxy->InfoProxyCommonList, i), proxy->TimeStamps, here, now));
        if (Diagnostics.Enabled)
            Diagnostics.Event($"rebuilt {this.all.Count} rows, {here}");
    }

    private PersonRow ToRow(in CharacterData friend, int level, ReadOnlySpan<int> since, Surroundings here, long now)
    {
        var accepted = IsAccepted(friend);
        var received = IsRequest(friend);
        var situation = RowBuilder.Situation(friend, here) with { IsFriend = true, Pending = !accepted, CanAnswer = received && FriendRequests.CanAnswer, HasName = friend.Name[0] != 0 };
        var row = this.builder.BuildFriend(friend, PersonActions.For(situation), level);
        if (received)
            row = row with { Place = "Wants to be your friend", OnOtherWorld = false, WantsToBeFriends = true };
        else if ((friend.ExtraFlags & FriendshipMask) == FriendshipSent)
            row = row with { Place = "Waiting for their answer", OnOtherWorld = false };
        var seenAt = this.config.ShowLastSeen && accepted && !row.Online ? this.config.SeenOnline.GetValueOrDefault(friend.ContentId) : 0;
        return row with
        {
            Group = Math.Max((int)friend.Group, 0),
            Number = friend.Sort,
            Since = friend.Sort < since.Length ? since[friend.Sort] : 0,
            Note = this.config.Notes.GetValueOrDefault(friend.ContentId, string.Empty),
            OldNames = this.names.OldNames(row.Name, friend.HomeWorld),
            SeenAt = seenAt,
            LastSeen = seenAt > 0 && row.CurrentWorld.Length > 0 ? StatusText.LastSeen(TimeSpan.FromSeconds(now - seenAt)) : string.Empty,
            Color = this.config.Colors.TryGetValue(friend.ContentId, out var color) ? color : null,
        };
    }
}

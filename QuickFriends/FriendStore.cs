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

    private readonly Configuration config;
    private readonly RowBuilder builder;
    private readonly ChangeCheck changes = new();
    private readonly List<PersonRow> all = [];
    private readonly List<PersonRow> visible = [];
    private bool filterOutdated = true;
    private byte? requestAtLogout;

    public FriendStore(Configuration config, RowBuilder builder)
    {
        this.config = config;
        this.builder = builder;
        this.Filter = new FriendFilter { Sort = config.Sort, Groups = config.Groups, OnlineFirst = config.OnlineFirst };
    }

    public FriendFilter Filter { get; }

    public IReadOnlyList<PersonRow> All => this.all;

    public IReadOnlyList<PersonRow> Visible => this.visible;

    public static bool ListReady => *((byte*)InfoProxyFriendList.Instance() + ListReadyOffset) != 0;

    public static bool IsAccepted(in CharacterData friend) => (friend.ExtraFlags & FriendshipMask) == FriendshipAccepted;

    public void Update()
    {
        if (this.changes.IsDue())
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
        // The game keeps the old character's friends in memory until the next one asks for theirs.
        var proxy = InfoProxyFriendList.Instance();
        this.requestAtLogout = proxy == null ? null : proxy->CurrentRequestId;
    }

    public void NotesOrColorsChanged() => this.changes.Reset();

    public void FilterChanged()
    {
        this.filterOutdated = true;
        if (this.config.Sort == this.Filter.Sort && this.config.Groups == this.Filter.Groups && this.config.OnlineFirst == this.Filter.OnlineFirst)
            return;
        this.config.Sort = this.Filter.Sort;
        this.config.Groups = this.Filter.Groups;
        this.config.OnlineFirst = this.Filter.OnlineFirst;
        this.config.Save();
    }

    private void CheckFriends()
    {
        var proxy = InfoProxyFriendList.Instance();
        if (proxy == null || !Services.PlayerState.IsLoaded || (GameVersion.IsTested && !ListReady) || proxy->CurrentRequestId == this.requestAtLogout)
            return;

        this.requestAtLogout = null;
        var friends = proxy->CharDataSpan;
        var here = Surroundings.Now();
        if (!this.changes.HasChanged(friends, HashCode.Combine(here, RowBuilder.LevelsHash(&proxy->InfoProxyCommonList, friends.Length))))
            return;

        this.filterOutdated = true;
        this.all.Clear();
        for (var i = 0; i < friends.Length; i++)
            this.all.Add(this.ToRow(friends[i], RowBuilder.Level(&proxy->InfoProxyCommonList, i), proxy->TimeStamps, here));
        if (Diagnostics.Enabled)
            Diagnostics.Event($"rebuilt {this.all.Count} rows, {here}");
    }

    private PersonRow ToRow(in CharacterData friend, int level, ReadOnlySpan<int> since, Surroundings here)
    {
        var situation = RowBuilder.Situation(friend, here) with { IsFriend = true, Pending = !IsAccepted(friend) };
        return this.builder.BuildFriend(friend, PersonActions.For(situation), level) with
        {
            Group = Math.Max((int)friend.Group, 0),
            Number = friend.Sort,
            Since = friend.Sort < since.Length ? since[friend.Sort] : 0,
            Note = this.config.Notes.GetValueOrDefault(friend.ContentId, string.Empty),
            Color = this.config.Colors.TryGetValue(friend.ContentId, out var color) ? color : null,
        };
    }
}

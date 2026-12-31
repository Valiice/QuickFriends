using System.Diagnostics;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;

namespace QuickFriends;

public sealed unsafe class StatusChecker : IDisposable
{
    // Not named in ClientStructs: receives the reply to RequestFriendInfo.
    private const int StatusReplySlot = 9;

    // Not named in ClientStructs: set once the server answered about this friend.
    private const int AnsweredOffset = 0x18;
    private static readonly TimeSpan LookAgainTime = TimeSpan.FromSeconds(2);

    // A login resets the game's timer, which could let a group out too soon after the last one.
    private static readonly TimeSpan PauseAfterLogout = TimeSpan.FromSeconds(10);

    private readonly Configuration config;
    private readonly GroupCheck groupCheck = new();
    private readonly GroupCheckWait groupWait = new();
    private readonly Hook<StatusReplyDelegate> replyHook;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private CancellationTokenSource? ticking;
    private CancellationTokenSource? waiting;
    private bool isFullCheck;
    private string lastWait = string.Empty;
    private TimeSpan? loggedOutAt;
    private (int Answered, int Changed, int KnownChanged) groupReply;

    public StatusChecker(Configuration config)
    {
        this.config = config;
        var table = (nint*)InfoProxyFriendList.Instance()->VirtualTable;
        this.replyHook = Services.GameInterop.HookFromAddress<StatusReplyDelegate>(table[StatusReplySlot], this.OnReply);
        Services.ClientState.Logout += this.OnLogout;
    }

    private delegate void StatusReplyDelegate(InfoProxyFriendList* list, nint reply, ulong contentId);

    public StatusSchedule Schedule { get; } = new();

    public int SecondsLeft => (int)Math.Ceiling(this.Schedule.Remaining(this.clock.Elapsed).TotalSeconds);

    public bool IsSlow => this.Schedule.IsSlow(this.clock.Elapsed);

    public void Start()
    {
        var wasWaiting = this.waiting is not null;
        this.Stop();
        if (!FriendStore.ListReady)
            return;

        var friends = ReadFriends();
        if (this.groupCheck.CanSend)
            this.Schedule.StartGroups(friends, gameIsAsking: wasWaiting && IsInQueue(friends));
        else
            this.Schedule.Start(friends);
        this.isFullCheck = true;
        this.Begin();
    }

    public bool StartGroupCheck() => this.config.CheckUnknown && this.groupCheck.StartOncePerLogin();

    public void AskHeard(HeardFriends heard, bool isFresh)
    {
        if (!this.config.CheckUnknown || !FriendStore.ListReady)
            return;

        var inGroups = GroupCheck.ReadQueue(out _);
        inGroups.UnionWith(this.Schedule.StillInGroups);
        var due = heard.TakeDue(ReadFriends(), inGroups, isFresh, this.clock.Elapsed);
        if (due.Count > 0)
            Diagnostics.Event($"checking {due.Count} friends heard in chat, fresh list {isFresh}");
        foreach (var friend in due)
            this.Ask(friend);
    }

    public void StartUnknown()
    {
        if (!this.config.CheckUnknown || !FriendStore.ListReady || (this.Schedule.Running && this.isFullCheck))
            return;

        var friends = ReadFriends();
        if (this.IsGroupCheckRunning(friends) || this.Schedule.IsAskingAnyone)
        {
            this.LookAgainSoon();
            return;
        }

        this.Stop();
        this.Schedule.StartUnknown(friends, this.clock.Elapsed);
        this.Begin();
    }

    public void Ask(ulong contentId)
    {
        var wasRunning = this.Schedule.Running;
        this.Schedule.Ask(contentId);
        if (wasRunning)
            return;
        this.isFullCheck = false;
        this.Begin();
    }

    public void Stop()
    {
        if (this.Schedule.Running)
            Diagnostics.Event($"stopped checking at {this.Schedule.Done} of {this.Schedule.Total}");
        Cancel(ref this.waiting);
        Cancel(ref this.ticking);
        this.replyHook.Disable();
        this.Schedule.Stop();
        this.isFullCheck = false;
    }

    public void Dispose()
    {
        Services.ClientState.Logout -= this.OnLogout;
        this.Stop();
        this.replyHook.Dispose();
    }

    private static List<FriendStatus> ReadFriends()
    {
        var friends = new List<FriendStatus>();
        foreach (ref readonly var friend in InfoProxyFriendList.Instance()->CharDataSpan)
        {
            friends.Add(new FriendStatus(
                friend.ContentId,
                friend.State.HasFlag(InfoProxyCommonList.CharacterData.OnlineStatus.Online),
                friend.IsOtherServer,
                !FriendStore.IsAccepted(friend),
                IsKnown(friend),
                friend.Index != null && *((byte*)friend.Index + AnsweredOffset) != 0));
        }

        return friends;
    }

    private static bool IsInQueue(List<FriendStatus> friends)
    {
        var queued = GroupCheck.ReadQueue(out _);
        return friends.Any(f => !f.Answered && queued.Contains(f.ContentId));
    }

    private static bool IsKnown(in InfoProxyCommonList.CharacterData friend) =>
        friend.CurrentWorld != 0 || friend.State.HasFlag(InfoProxyCommonList.CharacterData.OnlineStatus.Online);

    private void Begin()
    {
        Diagnostics.Event($"checking {this.Schedule.Total} friends, everyone {this.isFullCheck}");
        if (!this.Schedule.Running)
            return;

        Cancel(ref this.ticking);
        this.ticking = new CancellationTokenSource();
        this.replyHook.Enable();
        this.Tick();
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    private bool IsGroupCheckRunning(List<FriendStatus> friends)
    {
        var queued = GroupCheck.ReadQueue(out _).Count;
        var unanswered = friends.Count(f => !f.Answered);
        var isRunning = this.groupWait.IsNeeded(queued, unanswered, this.clock.Elapsed);
        if (Diagnostics.Enabled)
            Diagnostics.Changed(ref this.lastWait, $"group check: {queued} queued, {unanswered} unanswered, waiting {isRunning}");
        return isRunning;
    }

    private void LookAgainSoon()
    {
        Cancel(ref this.waiting);
        this.waiting = new CancellationTokenSource();
        Services.Framework.RunOnTick(this.LookAgain, LookAgainTime, cancellationToken: this.waiting.Token);
    }

    private void LookAgain()
    {
        if (this.Schedule.Running)
            this.LookAgainSoon();
        else
            this.StartUnknown();
    }

    private static string Describe(ulong contentId)
    {
        var friend = InfoProxyFriendList.Instance()->GetEntryByContentId(contentId);
        return friend == null ? "gone" : $"state {(ulong)friend->State:X} world {friend->CurrentWorld} home {friend->HomeWorld}";
    }

    private void OnLogout(int type, int code)
    {
        this.Stop();
        this.groupWait.Reset();
        this.loggedOutAt = this.clock.Elapsed;
    }

    private void Tick()
    {
        if (this.ticking is not { } current)
            return;

        if (this.Schedule.InGroups)
            this.SendGroup();
        if (this.Schedule.Next(this.clock.Elapsed) is { } contentId)
        {
            AgentFriendlist.Instance()->RequestFriendInfo(contentId);
            if (Diagnostics.Enabled)
                Diagnostics.Event($"sent check {this.Schedule.Done + 1} of {this.Schedule.Total}");
        }

        if (this.Schedule.Running)
        {
            Services.Framework.RunOnTick(this.Tick, this.Schedule.Wait(this.clock.Elapsed), cancellationToken: current.Token);
            return;
        }

        this.replyHook.Disable();
        Diagnostics.Event($"check finished, {this.Schedule.Unanswered} of {this.Schedule.Total} did not answer");
    }

    private void SendGroup()
    {
        if (this.groupReply.Answered > 0)
            Diagnostics.Event($"group reply {this.groupReply}, {this.Schedule.Done} of {this.Schedule.Total} done");
        this.groupReply = default;

        var now = this.clock.Elapsed;
        var queued = GroupCheck.ReadQueue(out var unsent);
        var isReady = GroupCheck.IsIdle && !(now - this.loggedOutAt < PauseAfterLogout);
        var group = this.Schedule.NextGroup(queued, isReady ? Math.Max(StatusSchedule.GroupSize - unsent, 0) : 0, now);
        if (group.Count > 0)
        {
            this.groupCheck.Send(group);
            Diagnostics.Event($"sent a group of {group.Count}, {unsent} others in it");
        }

        if (!this.Schedule.InGroups)
            Diagnostics.Event($"groups are over, {this.Schedule.Total - this.Schedule.Done} left to ask one by one");
    }

    private void CountGroupReply(string before, string after, bool wasKnown)
    {
        var changed = before == after ? 0 : 1;
        this.groupReply = (this.groupReply.Answered + 1, this.groupReply.Changed + changed, this.groupReply.KnownChanged + (wasKnown ? changed : 0));
    }

    private void OnReply(InfoProxyFriendList* list, nint reply, ulong contentId)
    {
        var before = Diagnostics.Enabled ? Describe(contentId) : null;
        var entry = InfoProxyFriendList.Instance()->GetEntryByContentId(contentId);
        var wasKnown = entry != null && IsKnown(*entry);
        this.replyHook.Original(list, reply, contentId);
        if (list != InfoProxyFriendList.Instance())
            return;

        var friend = list->GetEntryByContentId(contentId);
        if (before is not null && this.Schedule.InGroups && !this.Schedule.IsAsking(contentId))
        {
            this.CountGroupReply(before, Describe(contentId), wasKnown);
            before = null;
        }

        this.Schedule.Reply(contentId, friend != null && IsKnown(*friend));
        if (before is not null)
            Diagnostics.Event($"reply, {this.Schedule.Done} of {this.Schedule.Total} done, was {before}, now {Describe(contentId)}");
    }
}

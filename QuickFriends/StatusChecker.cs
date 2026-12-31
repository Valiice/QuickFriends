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

    private readonly Hook<StatusReplyDelegate> replyHook;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private CancellationTokenSource? ticking;
    private bool isFullCheck;

    public StatusChecker()
    {
        var table = (nint*)InfoProxyFriendList.Instance()->VirtualTable;
        this.replyHook = Services.GameInterop.HookFromAddress<StatusReplyDelegate>(table[StatusReplySlot], this.OnReply);
        Services.ClientState.Logout += this.OnLogout;
    }

    private delegate void StatusReplyDelegate(InfoProxyFriendList* list, nint reply, ulong contentId);

    public StatusSchedule Schedule { get; } = new();

    public void Start()
    {
        this.Stop();
        if (!FriendStore.ListReady)
            return;
        this.Schedule.Start(ReadFriends());
        this.isFullCheck = true;
        this.Begin();
    }

    public void StartUnknown()
    {
        if (!FriendStore.ListReady || (this.Schedule.Running && this.isFullCheck))
            return;
        this.Stop();
        this.Schedule.StartUnknown(ReadFriends(), this.clock.Elapsed);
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
        this.StopTicking();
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
                IsKnown(friend)));
        }

        return friends;
    }

    private static bool IsKnown(in InfoProxyCommonList.CharacterData friend) =>
        friend.CurrentWorld != 0 || friend.State.HasFlag(InfoProxyCommonList.CharacterData.OnlineStatus.Online);

    private void Begin()
    {
        Diagnostics.Event($"checking {this.Schedule.Total} friends, everyone {this.isFullCheck}");
        if (!this.Schedule.Running)
            return;

        this.StopTicking();
        this.ticking = new CancellationTokenSource();
        this.replyHook.Enable();
        this.Tick();
    }

    private void StopTicking()
    {
        this.ticking?.Cancel();
        this.ticking?.Dispose();
        this.ticking = null;
    }

    private static string Describe(ulong contentId)
    {
        var friend = InfoProxyFriendList.Instance()->GetEntryByContentId(contentId);
        return friend == null ? "gone" : $"state {(ulong)friend->State:X} world {friend->CurrentWorld} home {friend->HomeWorld}";
    }

    private void OnLogout(int type, int code) => this.Stop();

    private void Tick()
    {
        if (this.ticking is not { } current)
            return;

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

    private void OnReply(InfoProxyFriendList* list, nint reply, ulong contentId)
    {
        var before = Diagnostics.Enabled ? Describe(contentId) : null;
        this.replyHook.Original(list, reply, contentId);
        if (list != InfoProxyFriendList.Instance())
            return;

        var friend = list->GetEntryByContentId(contentId);
        this.Schedule.Reply(contentId, friend != null && IsKnown(*friend));
        if (Diagnostics.Enabled)
            Diagnostics.Event($"reply, {this.Schedule.Done} of {this.Schedule.Total} done, was {before}, now {Describe(contentId)}");
    }
}

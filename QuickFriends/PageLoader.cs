using System.Diagnostics;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Network;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;

namespace QuickFriends;

public readonly record struct LoadResult(int Friends, int Pages, int SentAtOnce, long Milliseconds, bool Fast);

public sealed unsafe class PageLoader : IDisposable
{
    private const string SendCallSignature = "C7 44 24 20 84 01 00 00 48 C7 44 24 28 20 00 00 00 E8 ?? ?? ?? ?? 80 BB";
    private const int SendCallOffset = 17;
    private const int CallBytes = 5;
    private const int PacketBytes = 0x1000;
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(3);

    private readonly Configuration config;
    private readonly Hook<InfoProxyFriendList.Delegates.AddPage> addPageHook;
    private readonly Hook<SendDelegate> sendHook;
    private readonly CancellationTokenSource unloading = new();
    private readonly byte[] packet = new byte[PacketBytes];
    private readonly Stopwatch clock = new();
    private PageLoad? load;
    private PageHeader? delivering;
    private bool hasPacket;
    private bool watching;
    private int pages;
    private TimeSpan lastProgress;

    public PageLoader(Configuration config)
    {
        this.config = config;
        var call = Services.SigScanner.ScanText(SendCallSignature) + SendCallOffset;
        var send = call + CallBytes + *(int*)(call + 1);
        this.sendHook = Services.GameInterop.HookFromAddress<SendDelegate>(send, this.OnSend);
        this.addPageHook = Services.GameInterop.HookFromAddress<InfoProxyFriendList.Delegates.AddPage>(
            (nint)InfoProxyFriendList.Instance()->VirtualTable->AddPage, this.OnPage);
        this.addPageHook.Enable();
        Services.ClientState.Logout += this.OnLogout;
    }

    private delegate byte SendDelegate(NetworkModuleProxy* network, byte* packet, uint a3, uint a4);

    public event Action? Started;

    public event Action? Loaded;

    public LoadResult? Last { get; private set; }

    public bool FellBack { get; private set; }

    public bool Loading => this.load is { Finished: false };

    public static byte CurrentRequest => InfoProxyFriendList.Instance()->CurrentRequestId;

    public static bool Refresh() => Services.PlayerState.IsLoaded && !GameActions.IsInCrossWorldDuty && InfoProxyFriendList.Instance()->RequestData();

    public void Dispose()
    {
        Services.ClientState.Logout -= this.OnLogout;
        this.unloading.Cancel();
        this.unloading.Dispose();
        this.addPageHook.Dispose();
        this.sendHook.Dispose();
    }

    private void OnLogout(int type, int code)
    {
        this.load = null;
        this.Last = null;
        this.sendHook.Disable();
    }

    private void OnPage(InfoProxyFriendList* friends, nint page)
    {
        try
        {
            this.Handle(friends, page);
        }
        catch (Exception e)
        {
            Diagnostics.Error(e, "loading a friend page");
            // The game ignores or replaces a page it already has, so handing it over again is safe.
            this.addPageHook.Original(friends, page);
        }
    }

    private void Handle(InfoProxyFriendList* friends, nint page)
    {
        var bytes = new ReadOnlySpan<byte>((void*)page, PageHeader.PageBytes);
        var header = PageHeader.Read(bytes);
        var isCurrent = header.RequestId == friends->CurrentRequestId;
        if (isCurrent && header.StartIndex == 0 && this.load?.IsFor(header) != true)
        {
            this.Begin(friends, header, page);
            return;
        }

        var action = isCurrent && this.load is not null ? this.load.Accept(header, bytes) : PageAction.NotOurs;
        this.Trace(header, action);
        switch (action)
        {
            case PageAction.NotOurs:
                this.addPageHook.Original(friends, page);
                return;
            case PageAction.Drop:
                return;
            case PageAction.Deliver:
                this.Deliver(friends, header, page);
                this.DeliverHeld(friends);
                break;
        }

        this.lastProgress = this.clock.Elapsed;
        if (this.load!.Finished)
            this.Complete(friends);
    }

    private void Begin(InfoProxyFriendList* friends, PageHeader first, nint page)
    {
        var expected = this.config.ExtraRequests && !this.FellBack ? this.config.FriendCounts.GetValueOrDefault(Services.PlayerState.ContentId) : 0;
        var started = this.load = new PageLoad(first, expected);
        this.clock.Restart();
        this.lastProgress = TimeSpan.Zero;
        this.pages = 1;
        this.hasPacket = false;
        this.Trace(first, PageAction.Deliver);
        this.Started?.Invoke();

        if (started.Extra.Count > 0)
            this.sendHook.Enable();
        this.HandToGame(friends, first, page);

        if (started.Finished)
            this.Complete(friends);
        else if (started.Extra.Count > 0)
            this.AskForTheRest(started);
    }

    private void AskForTheRest(PageLoad started)
    {
        if (!this.hasPacket)
        {
            Diagnostics.Event("the game's own page request looks different, loading normally");
            started.FallBack();
            this.sendHook.Disable();
            return;
        }

        foreach (var index in started.Extra)
            this.Send(index);
        this.WatchForStall(StallTimeout);
    }

    private void Deliver(InfoProxyFriendList* friends, PageHeader header, nint page)
    {
        this.HandToGame(friends, header, page);
        this.load!.Delivered(header);
        this.pages++;
    }

    private void DeliverHeld(InfoProxyFriendList* friends)
    {
        while (this.load!.TryTakeHeld(out var held))
        {
            fixed (byte* page = held)
                this.Deliver(friends, PageHeader.Read(held), (nint)page);
        }
    }

    private void HandToGame(InfoProxyFriendList* friends, PageHeader header, nint page)
    {
        this.delivering = header;
        try
        {
            this.addPageHook.Original(friends, page);
        }
        finally
        {
            this.delivering = null;
        }
    }

    private byte OnSend(NetworkModuleProxy* network, byte* data, uint a3, uint a4)
    {
        var request = new ReadOnlySpan<byte>(data, PageRequest.Bytes);
        if (this.delivering is { } page && PageRequest.IsFollowUp(request, page))
        {
            if (page.StartIndex == 0)
            {
                request.CopyTo(this.packet);
                this.hasPacket = true;
            }
            else if (this.load!.WasRequested(page.NextIndex))
            {
                return 1;
            }
        }

        return this.sendHook.Original(network, data, a3, a4);
    }

    private void Send(ushort startIndex)
    {
        PageRequest.SetStartIndex(this.packet, startIndex);
        fixed (byte* data = this.packet)
            this.sendHook.Original(Framework.Instance()->NetworkModuleProxy, data, 0, 0);
        if (Diagnostics.Enabled)
            Diagnostics.Event($"asked for page {startIndex}");
    }

    private void WatchForStall(TimeSpan delay)
    {
        if (this.watching)
            return;
        this.watching = true;
        Services.Framework.RunOnTick(this.CheckForStall, delay, cancellationToken: this.unloading.Token);
    }

    private void CheckForStall()
    {
        this.watching = false;
        if (!this.Loading || !this.sendHook.IsEnabled)
            return;

        var left = StallTimeout - (this.clock.Elapsed - this.lastProgress);
        if (left > TimeSpan.Zero)
        {
            this.WatchForStall(left);
            return;
        }

        var stillCurrent = this.packet[PageRequest.RequestIdOffset] == InfoProxyFriendList.Instance()->CurrentRequestId;
        if (this.FellBack || !stillCurrent)
        {
            Diagnostics.Event($"gave up waiting for page {this.load!.Expected}");
            this.sendHook.Disable();
            return;
        }

        Services.Log.Warning("Friend page {Page} never arrived. Loading normally until the plugin reloads.", this.load!.Expected);
        Diagnostics.Event($"page {this.load.Expected} never arrived, falling back");
        this.FellBack = true;
        this.load.FallBack();
        this.lastProgress = this.clock.Elapsed;
        this.Send(this.load.Expected);
        this.WatchForStall(StallTimeout);
    }

    private void Complete(InfoProxyFriendList* friends)
    {
        this.sendHook.Disable();
        var count = (int)friends->EntryCount;
        var sent = this.load!.Extra.Count;
        this.Last = new LoadResult(count, this.pages, sent, this.clock.ElapsedMilliseconds, sent > 0 && !this.FellBack);
        Diagnostics.Event($"loaded {this.Last}");
        this.Remember(count);
        this.Loaded?.Invoke();
    }

    private void Remember(int count)
    {
        var character = Services.PlayerState.ContentId;
        if (character == 0 || this.config.FriendCounts.GetValueOrDefault(character) == count)
            return;
        this.config.FriendCounts[character] = count;
        this.config.Save();
    }

    private void Trace(PageHeader page, PageAction action)
    {
        if (Diagnostics.Enabled)
            Diagnostics.Event($"page {page.StartIndex} next {page.NextIndex} request {page.RequestId} flag {page.Flag}: {action} at {this.clock.ElapsedMilliseconds} ms");
    }
}

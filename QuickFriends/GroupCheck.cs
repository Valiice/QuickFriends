using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace QuickFriends;

// The game's own check of friends with an unknown status: ten per request, one request every 10 s.
internal sealed unsafe class GroupCheck
{
    // From AgentFriendlist.Show: if the login flag is set, clear it and tell the friend list to start the check.
    private const string ShowSignature = "44 38 B3 ?? ?? ?? ?? 74 ?? 48 8B 4B 28 44 88 B3 ?? ?? ?? ?? E8 ?? ?? ?? ??";
    private const int LoginFlagOperand = 3;
    private const int CallOperand = 21;
    private const string EnqueueSignature = "48 89 74 24 10 57 48 83 EC 20 80 79 68 00 48 8B F2 48 8B F9 75 ?? 80 79 38 00";
    private const string SendSignature = "48 89 5C 24 10 48 89 74 24 18 48 89 7C 24 20 55 41 56 41 57 48 8D AC 24 E0 F0 FF FF B8 20 10 00 00";
    private const int QueueOffset = 0x8;
    private const int FirstTimerRunsOffset = 0x38;
    private const int GroupTimerRunsOffset = 0x68;
    private const int SlotsOffset = 0x70;
    private const int SlotBytes = 0x10;
    private const int SentOffset = 0x8;
    private const int Slots = 400;

    private readonly int loginFlagOffset;
    private readonly delegate* unmanaged<InfoProxyFriendList*, void> enable;
    private readonly delegate* unmanaged<byte*, ulong, void> enqueue;
    private readonly delegate* unmanaged<byte*, byte> send;

    public GroupCheck()
    {
        if (Services.SigScanner.TryScanText(EnqueueSignature, out var enqueueAddress) && Services.SigScanner.TryScanText(SendSignature, out var sendAddress))
        {
            this.enqueue = (delegate* unmanaged<byte*, ulong, void>)enqueueAddress;
            this.send = (delegate* unmanaged<byte*, byte>)sendAddress;
        }

        if (!Services.SigScanner.TryScanText(ShowSignature, out var show))
        {
            Diagnostics.Event("the game's own group check was not found");
            return;
        }

        this.loginFlagOffset = *(int*)(show + LoginFlagOperand);
        var call = show + CallOperand;
        this.enable = (delegate* unmanaged<InfoProxyFriendList*, void>)(call + sizeof(int) + *(int*)call);
    }

    // The group timer stops 10 s after the last group at the earliest.
    public static bool IsIdle => Queue[FirstTimerRunsOffset] == 0 && Queue[GroupTimerRunsOffset] == 0;

    public bool CanSend => this.send != null;

    private static byte* Queue => (byte*)InfoModule.Instance() + QueueOffset;

    public static HashSet<ulong> ReadQueue(out int unsent)
    {
        var ids = new HashSet<ulong>();
        unsent = 0;
        for (var i = 0; i < Slots; i++)
        {
            var slot = Queue + SlotsOffset + (i * SlotBytes);
            var id = *(ulong*)slot;
            if (id == 0)
                break;
            ids.Add(id);
            if (slot[SentOffset] == 0)
                unsent++;
        }

        return ids;
    }

    // Queueing starts the group timer, so the next group can go out 10 s from now at the earliest.
    public void Send(IReadOnlyList<ulong> ids)
    {
        foreach (var id in ids)
            this.enqueue(Queue, id);
        this.send(Queue);
    }

    public bool StartOncePerLogin()
    {
        if (this.enable == null)
            return false;
        var loginFlag = (byte*)AgentFriendlist.Instance() + this.loginFlagOffset;
        if (*loginFlag == 0)
            return false;

        *loginFlag = 0;
        this.enable(InfoProxyFriendList.Instance());
        Diagnostics.Event("first load since login, the game checks unknown friends in groups");
        return true;
    }
}

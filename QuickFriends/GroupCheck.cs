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
    private const int QueueOffset = 0x78;
    private const int QueueSlots = 400;
    private const int IdsPerSlot = 2;

    private readonly int loginFlagOffset;
    private readonly delegate* unmanaged<InfoProxyFriendList*, void> enable;

    public GroupCheck()
    {
        if (!Services.SigScanner.TryScanText(ShowSignature, out var show))
        {
            Diagnostics.Event("the game's own group check was not found");
            return;
        }

        this.loginFlagOffset = *(int*)(show + LoginFlagOperand);
        var call = show + CallOperand;
        this.enable = (delegate* unmanaged<InfoProxyFriendList*, void>)(call + sizeof(int) + *(int*)call);
    }

    public static int Queued
    {
        get
        {
            var queue = (ulong*)((byte*)InfoModule.Instance() + QueueOffset);
            var count = 0;
            while (count < QueueSlots && queue[count * IdsPerSlot] != 0)
                count++;
            return count;
        }
    }

    public void StartOncePerLogin()
    {
        if (this.enable == null)
            return;
        var loginFlag = (byte*)AgentFriendlist.Instance() + this.loginFlagOffset;
        if (*loginFlag == 0)
            return;

        *loginFlag = 0;
        this.enable(InfoProxyFriendList.Instance());
        Diagnostics.Event("first load since login, the game checks unknown friends in groups");
    }
}

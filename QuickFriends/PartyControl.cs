using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;

namespace QuickFriends;

internal static unsafe class PartyControl
{
    // The numbers the game's own Party Members window sends for its buttons.
    private const int MemberClicked = 1;
    private const int ButtonPressed = 2;
    private const int LeaveButton = 2;
    private const int DisbandButton = 3;
    private const int MoveMember = 4;
    private const int SortButton = 7;
    private const int ConvertButton = 8;
    private const int ListSettingsButton = 9;
    private const int LogSettingsButton = 10;

    // Not named in ClientStructs: the party list the window works on, empty until that window was opened once.
    private const int AgentListOffset = 0x30;

    public static bool IsLeader()
    {
        if (InfoProxyCrossRealm.IsCrossRealmParty())
            return InfoProxyCrossRealm.IsLocalPlayerPartyLeader();
        var party = Services.PartyList;
        return party.Length > 0 && party[(int)party.PartyLeaderIndex]?.ContentId == Services.PlayerState.ContentId;
    }

    public static bool CanInvite() =>
        IsLeader() || (Services.PartyList.Length == 0 && !InfoProxyCrossRealm.IsCrossRealmParty());

    public static int Size() => InfoProxyCrossRealm.IsCrossRealmParty() ? InfoProxyCrossRealm.GetPartyMemberCount() : Services.PartyList.Length;

    public static void Refresh()
    {
        InfoProxyPartyMember.Instance()->RequestData();
        if (InfoProxyCrossRealm.IsCrossRealmParty())
            InfoProxyCrossRealm.Instance()->RequestData();
    }

    public static void Run(PartyCommand command) => Press(command switch
    {
        PartyCommand.Leave => LeaveButton,
        PartyCommand.Disband => DisbandButton,
        PartyCommand.Sort => SortButton,
        PartyCommand.Convert => ConvertButton,
        _ => throw new ArgumentOutOfRangeException(nameof(command), command, null),
    });

    public static void OpenListSettings() => Press(ListSettingsButton);

    public static void OpenLogSettings() => Press(LogSettingsButton);

    public static void Move(ulong contentId, int by)
    {
        var members = InfoProxyPartyMember.Instance()->CharDataSpan;
        for (var i = 0; i < members.Length; i++)
        {
            if (members[i].ContentId != contentId)
                continue;
            if (i + by >= 0 && i + by < members.Length)
                Press(MoveMember, i, i + by);
            return;
        }
    }

    public static void OpenMenu(int index)
    {
        PrepareList();
        AgentMessage.Send((AgentInterface*)AgentPartyMember.Instance(), [MemberClicked, 0, index]);
    }

    public static void Promote(string name, ulong contentId)
    {
        if (CanUseButtons())
            AgentPartyMember.Instance()->Promote(name, 0, contentId);
    }

    public static void Kick(string name, ulong contentId)
    {
        if (CanUseButtons())
            AgentPartyMember.Instance()->Kick(name, 0, contentId);
    }

    private static bool CanUseButtons()
    {
        if (!GameVersion.IsTested)
            ListReplacer.PressPartyMembers();
        return GameVersion.IsTested;
    }

    private static void Press(int button, int from = 0, int to = 0)
    {
        if (!CanUseButtons())
            return;

        PrepareList();
        Diagnostics.Event($"party button {button} from {from} to {to}");
        AgentMessage.Send((AgentInterface*)AgentPartyMember.Instance(), [ButtonPressed, button, from, to]);
    }

    private static void PrepareList()
    {
        var list = (InfoProxyPartyMember**)((byte*)AgentPartyMember.Instance() + AgentListOffset);
        if (*list == null)
            *list = InfoProxyPartyMember.Instance();
    }
}

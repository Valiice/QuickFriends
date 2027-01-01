using Dalamud.Game.ClientState.Conditions;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;
using QuickFriends.Core;

namespace QuickFriends;

internal static unsafe class GameActions
{
    private const PersonAction PartyActions = PersonAction.MoveUp | PersonAction.MoveDown | PersonAction.Promote | PersonAction.Kick;

    public static bool IsInDuty =>
        Services.Condition[ConditionFlag.BoundByDuty] || Services.Condition[ConditionFlag.BoundByDuty56] || Services.Condition[ConditionFlag.BoundByDuty95];

    // The game has no friend list there: asking for it only empties the copy it had.
    public static bool IsInCrossWorldDuty => InfoModule.Instance()->IsInCrossWorldDuty();

    public static void Run(PersonAction action, PersonRow row)
    {
        var person = (action & PartyActions) == 0 ? Find(row.ContentId) : InfoProxyPartyMember.Instance()->GetEntryByContentId(row.ContentId);
        if (person != null)
            RunFor(action, row, person);
    }

    public static void RunFor(PersonAction action, PersonRow row, InfoProxyCommonList.CharacterData* person)
    {
        Diagnostics.Event($"button {action}");
        switch (action)
        {
            case PersonAction.Estate:
                AgentFriendlist.Instance()->OpenFriendEstateTeleportation(person->ContentId);
                break;
            case PersonAction.Invite:
                Invite(person);
                break;
            case PersonAction.PartyFinder:
                AgentLookingForGroup.Instance()->OpenListingByContentId(person->ContentId);
                break;
            case PersonAction.Tell:
                StartTell(row);
                break;
            case PersonAction.Plate:
                AgentCharaCard.Instance()->OpenCharaCard(person->ContentId);
                break;
            case PersonAction.SearchInfo:
                AgentDetail.Instance()->OpenForCharacterData(person);
                break;
            case PersonAction.Recheck:
                AgentFriendlist.Instance()->RequestFriendInfo(person->ContentId);
                break;
            case PersonAction.MoveUp:
                PartyControl.Move(row.ContentId, -1);
                break;
            case PersonAction.MoveDown:
                PartyControl.Move(row.ContentId, 1);
                break;
            case PersonAction.Promote:
                PartyControl.Promote(row.Name, row.ContentId);
                break;
            case PersonAction.Kick:
                PartyControl.Kick(row.Name, row.ContentId);
                break;
        }
    }

    public static string LodestoneLink(PersonRow friend) =>
        $"https://eu.finalfantasyxiv.com/lodestone/character/?q={Uri.EscapeDataString(friend.Name)}&worldname={Uri.EscapeDataString(friend.HomeWorld)}";

    public static void OpenLodestone(PersonRow friend) => Util.OpenLink(LodestoneLink(friend));

    private static InfoProxyCommonList.CharacterData* Find(ulong contentId)
    {
        var person = InfoProxyFriendList.Instance()->GetEntryByContentId(contentId);
        return person != null ? person : InfoProxyPartyMember.Instance()->GetEntryByContentId(contentId);
    }

    private static void Invite(InfoProxyCommonList.CharacterData* person)
    {
        var party = InfoProxyPartyInvite.Instance();
        if (person->CurrentWorld == Services.PlayerState.CurrentWorld.RowId)
            party->InviteToParty(person->ContentId, person->NameString, person->CurrentWorld);
        else
            party->InviteToPartyContentId(person->ContentId, person->CurrentWorld);
    }

    // A tell command without a message only points the chat input at that person.
    private static void StartTell(PersonRow friend)
    {
        using var command = new Utf8String($"/tell {friend.Name}@{friend.HomeWorld}");
        RaptureShellModule.Instance()->ExecuteCommandInner(&command, UIModule.Instance());
    }
}

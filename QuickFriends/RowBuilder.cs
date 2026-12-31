using System.Globalization;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using QuickFriends.Core;
using CharacterData = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;
using GrandCompany = FFXIVClientStructs.FFXIV.Client.UI.Agent.GrandCompany;
using StatusFlag = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.OnlineStatus;

namespace QuickFriends;

internal readonly record struct Surroundings(uint World, uint DataCenter, bool CanInvite)
{
    public static Surroundings Now()
    {
        var world = Services.PlayerState.CurrentWorld;
        return new Surroundings(world.RowId, world.ValueNullable?.DataCenter.RowId ?? 0, PartyControl.CanInvite());
    }
}

internal sealed unsafe class RowBuilder(OnlineStatuses statuses)
{
    public const uint FirstCompanyIcon = 60870;

    // Every player list in the game's interface data has a row of 12 numbers per person, with the level second.
    private const int NumbersPerPerson = 12;
    private const int LevelNumber = 1;

    private const StatusFlag PartyFlags = StatusFlag.PartyLeader | StatusFlag.PartyMember | StatusFlag.PartyLeaderCrossWorld | StatusFlag.PartyMemberCrossWorld
        | StatusFlag.AllianceLeader | StatusFlag.AlliancePartyLeader | StatusFlag.AlliancePartyMember;

    public static int Level(InfoProxyCommonList* list, int index)
    {
        var numbers = AtkStage.Instance()->GetNumberArrayData((NumberArrayType)list->NumberArrayIndex);
        var at = (index * NumbersPerPerson) + LevelNumber;
        return numbers != null && at < numbers->Size ? numbers->IntArray[at] : 0;
    }

    public static int LevelsHash(InfoProxyCommonList* list, int count)
    {
        var hash = 0;
        for (var i = 0; i < count; i++)
            hash = HashCode.Combine(hash, Level(list, i));
        return hash;
    }

    public static PersonSituation Situation(in CharacterData person, Surroundings here) => new()
    {
        Online = (person.State & StatusFlag.Online) != 0,
        Busy = (person.State & StatusFlag.Busy) != 0,
        InParty = (person.State & PartyFlags) != 0,
        Recruiting = (person.State & StatusFlag.RecruitingPartyMembers) != 0,
        OnMyWorld = person.CurrentWorld == here.World,
        OnMyDataCenter = here.DataCenter != 0 && PublicWorld(person.CurrentWorld)?.DataCenter.RowId == here.DataCenter,
        LivesOnMyWorld = person.HomeWorld == here.World,
        ShownFromOtherWorld = person.IsOtherServer || person.CurrentWorld == 0,
        CanInvite = here.CanInvite,
    };

    public PersonRow Build(in CharacterData person, PersonAction actions, int level = 0)
    {
        var world = PublicWorld(person.CurrentWorld)?.Name.ExtractText() ?? string.Empty;
        var place = PlaceName(person);
        var name = person.NameString;
        return new PersonRow
        {
            ContentId = person.ContentId,
            Name = name.Length == 0 ? "(name not available)" : name,
            HomeWorld = Services.DataManager.GetExcelSheet<World>().GetRowOrDefault(person.HomeWorld)?.Name.ExtractText() ?? string.Empty,
            CurrentWorld = world,
            Place = place.Length == 0 ? world : place,
            FreeCompany = person.FCTagString,
            Job = person.Job,
            Level = level > 0 ? level.ToString(CultureInfo.InvariantCulture) : string.Empty,
            Languages = (byte)person.Languages,
            ClientLanguage = (byte)person.ClientLanguage,
            Online = (person.State & StatusFlag.Online) != 0,
            StatusIcon = statuses[statuses.Shown((ulong)person.State)].Icon,
            CompanyIcon = person.GrandCompany == GrandCompany.None ? 0 : FirstCompanyIcon + (uint)person.GrandCompany,
            Actions = actions,
        };
    }

    public PersonRow BuildFriend(in CharacterData friend, PersonAction actions, int level)
    {
        var row = this.Build(friend, actions, level);
        return row with
        {
            Place = StatusText.Whereabouts(PlaceName(friend), row.CurrentWorld, row.Online),
            OnOtherWorld = row.Online && friend.IsOtherServer,
        };
    }

    private static string PlaceName(in CharacterData person) =>
        Services.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(person.Location)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;

    // Row 0 is an internal world the game uses for people whose world is not known yet.
    private static World? PublicWorld(uint id) =>
        Services.DataManager.GetExcelSheet<World>().GetRowOrDefault(id) is { IsPublic: true } known ? known : null;
}

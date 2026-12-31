using FFXIVClientStructs.FFXIV.Client.UI.Info;
using Lumina.Excel.Sheets;
using QuickFriends.Core;

namespace QuickFriends;

internal sealed unsafe class PartyStore(RowBuilder builder)
{
    private readonly ChangeCheck changes = new();
    private readonly List<PersonRow> members = [];
    private int size;

    public IReadOnlyList<PersonRow> Members => this.members;

    public PartyState State { get; private set; }

    public PartyBonus Bonus { get; private set; } = PartyBonus.For([]);

    public void Update()
    {
        if (this.changes.IsDue())
            this.CheckMembers();
    }

    public void Clear()
    {
        this.members.Clear();
        this.State = default;
        this.changes.Reset();
    }

    private void CheckMembers()
    {
        var list = InfoProxyPartyMember.Instance();
        if (list == null || !Services.PlayerState.IsLoaded)
            return;

        var currentSize = PartyControl.Size();
        if (currentSize != this.size)
            PartyControl.Refresh();
        this.size = currentSize;

        var people = list->CharDataSpan;
        var here = Surroundings.Now();
        var state = new PartyState { Members = people.Length, IsLeader = PartyControl.IsLeader(), IsCrossWorld = InfoProxyCrossRealm.IsCrossRealmParty() };
        var surroundings = HashCode.Combine(here, state);
        for (var i = 0; i < people.Length; i++)
            surroundings = HashCode.Combine(surroundings, RowBuilder.Level(&list->InfoProxyCommonList, i));
        if (!this.changes.HasChanged(people, surroundings))
            return;

        this.State = state;
        this.members.Clear();
        var jobs = Services.DataManager.GetExcelSheet<ClassJob>();
        var roles = new byte[people.Length];
        for (var i = 0; i < people.Length; i++)
        {
            ref readonly var person = ref people[i];
            var isMe = person.ContentId == Services.PlayerState.ContentId;
            var actions = PersonActions.ForPartyMember(RowBuilder.Situation(person, here), state, i, isMe);
            this.members.Add(builder.Build(person, actions, RowBuilder.Level(&list->InfoProxyCommonList, i)));
            roles[i] = jobs.GetRowOrDefault(person.Job) is { } job ? PartyBonus.RoleOf(job.PartyBonus, job.Role) : (byte)0;
        }

        this.Bonus = PartyBonus.For(roles);
        if (Diagnostics.Enabled)
            Diagnostics.Event($"party {state}, bonus {this.Bonus}, levels {string.Join(",", this.members.Select(member => member.Level))}, statuses {string.Join(",", people.ToArray().Select(person => $"{(ulong)person.State:X}"))}");
    }
}

using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PartyTests
{
    private const PersonAction PartyButtons = PersonAction.MoveUp | PersonAction.MoveDown | PersonAction.Promote | PersonAction.Kick;

    private static readonly PartyState Leader = new() { Members = 4, IsLeader = true };

    private static readonly PersonSituation Member = new()
    {
        Online = true,
        OnMyWorld = true,
        OnMyDataCenter = true,
        InParty = true,
    };

    [Fact]
    public void AloneThereIsNothingToDo()
    {
        var alone = Leader with { Members = 1 };

        Assert.Equal(PartyCommand.None, alone.Commands);
        Assert.Equal(PersonAction.None, PersonActions.ForPartyMember(Member, alone, 0, isMe: false) & PartyButtons);
    }

    [Fact]
    public void ALeaderCanDisbandButOnlyConvertAcrossWorlds()
    {
        Assert.Equal(PartyCommand.Leave | PartyCommand.Disband | PartyCommand.Sort, Leader.Commands);
        Assert.Equal(PartyCommand.Leave | PartyCommand.Disband | PartyCommand.Sort | PartyCommand.Convert, (Leader with { IsCrossWorld = true }).Commands);
    }

    [Fact]
    public void AMemberCanOnlyLeaveAndSort() =>
        Assert.Equal(PartyCommand.Leave | PartyCommand.Sort, (Leader with { IsLeader = false, IsCrossWorld = true }).Commands);

    [Fact]
    public void ALeaderCanKickAndPromoteOthersButNotThemselves()
    {
        Assert.Equal(PartyButtons, PersonActions.ForPartyMember(Member, Leader, 2, isMe: false) & PartyButtons);
        Assert.Equal(PersonAction.None, PersonActions.ForPartyMember(Member, Leader, 0, isMe: true) & PartyButtons);
    }

    [Fact]
    public void AMemberCanOnlyReorder() =>
        Assert.Equal(PersonAction.MoveUp, PersonActions.ForPartyMember(Member, Leader with { IsLeader = false }, 3, isMe: false) & PartyButtons);

    [Theory]
    [InlineData(0, PersonAction.None)]
    [InlineData(1, PersonAction.MoveDown)]
    [InlineData(2, PersonAction.MoveUp | PersonAction.MoveDown)]
    [InlineData(3, PersonAction.MoveUp)]
    public void NobodyMovesPastYouAtTheTop(int position, PersonAction moves) =>
        Assert.Equal(moves, PersonActions.ForPartyMember(Member, Leader, position, isMe: position == 0) & (PersonAction.MoveUp | PersonAction.MoveDown));

    [Fact]
    public void TwoPeopleHaveNothingToSort()
    {
        var pair = Leader with { Members = 2 };

        Assert.Equal(PartyCommand.Leave | PartyCommand.Disband, pair.Commands);
        Assert.Equal(PersonAction.Promote | PersonAction.Kick, PersonActions.ForPartyMember(Member, pair, 1, isMe: false) & PartyButtons);
    }

    [Fact]
    public void YouGetNoTellToYourself()
    {
        Assert.True(PersonActions.ForPartyMember(Member, Leader, 1, isMe: false).HasFlag(PersonAction.Tell));
        Assert.False(PersonActions.ForPartyMember(Member, Leader, 1, isMe: true).HasFlag(PersonAction.Tell));
    }

    [Theory]
    [InlineData("1", 0, "Tank 1   Healer 0   Melee 0   Physical ranged 0   Magical ranged 0")]
    [InlineData("1,1,2,3", 3, "Tank 2   Healer 1   Melee 1   Physical ranged 0   Magical ranged 0")]
    [InlineData("1,2,3,4,5,3,2,1", 5, "Tank 2   Healer 2   Melee 2   Physical ranged 1   Magical ranged 1")]
    [InlineData("0,0,2", 1, "Tank 0   Healer 1   Melee 0   Physical ranged 0   Magical ranged 0")]
    public void EveryDifferentRoleAddsOnePercentInAParty(string roles, int percent, string counts)
    {
        var bonus = PartyBonus.For(roles.Split(',').Select(byte.Parse).ToArray());

        Assert.Equal(percent, bonus.Percent);
        Assert.Equal(counts, bonus.Roles);
    }

    [Theory]
    [InlineData(4, 2, 3)]
    [InlineData(3, 2, 3)]
    [InlineData(4, 3, 4)]
    [InlineData(1, 1, 1)]
    [InlineData(7, 0, 7)]
    public void MeleeJobsCountAsMelee(byte partyBonus, byte role, byte expected) =>
        Assert.Equal(expected, PartyBonus.RoleOf(partyBonus, role));
}

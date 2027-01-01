using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PersonActionsTests
{
    private static readonly PersonSituation Nearby = new()
    {
        Online = true,
        OnMyWorld = true,
        OnMyDataCenter = true,
        LivesOnMyWorld = true,
        IsFriend = true,
        CanInvite = true,
    };

    [Fact]
    public void AFriendRequestCanOnlyBeAnswered() =>
        Assert.Equal(PersonAction.Answer | PersonAction.Accept, PersonActions.For(Nearby with { Pending = true, CanAnswer = true, HasName = true }));

    [Fact]
    public void AFriendRequestWithoutANameCannotBeAccepted() =>
        Assert.Equal(PersonAction.Answer, PersonActions.For(Nearby with { Pending = true, CanAnswer = true }));

    [Fact]
    public void AFriendOnYourWorldHasEveryNormalButton() =>
        Assert.Equal(PersonAction.Estate | PersonAction.Invite | PersonAction.Tell | PersonAction.Plate | PersonAction.SearchInfo, PersonActions.For(Nearby));

    [Fact]
    public void ARecruitingFriendOffersPartyFinderEvenWhenYouCannotInvite() =>
        Assert.Equal(PersonAction.PartyFinder, PersonActions.For(Nearby with { Recruiting = true, InParty = true, CanInvite = false }) & (PersonAction.PartyFinder | PersonAction.Invite));

    [Fact]
    public void NobodyIsInvitedWhenItCannotWork()
    {
        Assert.False(PersonActions.For(Nearby with { InParty = true }).HasFlag(PersonAction.Invite));
        Assert.False(PersonActions.For(Nearby with { Busy = true }).HasFlag(PersonAction.Invite));
        Assert.False(PersonActions.For(Nearby with { CanInvite = false }).HasFlag(PersonAction.Invite));
    }

    [Fact]
    public void ABusyFriendGetsNoTell() => Assert.False(PersonActions.For(Nearby with { Busy = true }).HasFlag(PersonAction.Tell));

    [Fact]
    public void AnOfflineFriendKeepsEstateAndPlate() =>
        Assert.Equal(PersonAction.Estate | PersonAction.Plate | PersonAction.SearchInfo, PersonActions.For(Nearby with { Online = false }));

    [Fact]
    public void AFriendOnAnotherWorldCanBeRechecked()
    {
        var away = Nearby with { OnMyWorld = false, LivesOnMyWorld = false, ShownFromOtherWorld = true };

        Assert.Equal(PersonAction.Recheck | PersonAction.Invite | PersonAction.Tell | PersonAction.Plate, PersonActions.For(away));
        Assert.Equal(PersonAction.Recheck, PersonActions.For(away with { OnMyDataCenter = false }));
    }

    [Fact]
    public void AnOpenFriendRequestHasNoButtons() => Assert.Equal(PersonAction.None, PersonActions.For(Nearby with { Pending = true }));

    [Fact]
    public void AStrangerHasNoEstateButton() =>
        Assert.Equal(PersonAction.Invite | PersonAction.Tell | PersonAction.Plate | PersonAction.SearchInfo, PersonActions.For(Nearby with { IsFriend = false }));
}

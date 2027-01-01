using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class StatusScheduleTests
{
    private readonly StatusSchedule schedule = new();

    [Fact]
    public void ChecksOnlyFriendsOnOtherWorldsAndOnlineOnesFirst()
    {
        this.schedule.Start([Away(1), Away(2, online: true), Away(3) with { OtherWorld = false }, Away(4) with { Pending = true }, Away(5, online: true)]);

        Assert.Equal(3, this.schedule.Total);
        Assert.Equal([2, 5, 1], this.AnswerEverything());
        Assert.False(this.schedule.Running);
        Assert.Equal(3, this.schedule.Done);
    }

    [Fact]
    public void WaitsForThePaceAfterTheLastAnsweredCheck()
    {
        this.schedule.Start([Away(1), Away(2)]);
        Assert.Equal(1ul, this.schedule.Next(At(10)));
        this.schedule.Reply(1);

        Assert.Null(this.schedule.Next(At(12.79)));
        Assert.Equal(TimeSpan.FromMilliseconds(10), this.schedule.Wait(At(12.79)));
        Assert.Equal(2ul, this.schedule.Next(At(12.8)));
    }

    [Fact]
    public void ARestartKeepsThePace()
    {
        this.schedule.Start([Away(1)]);
        this.schedule.Next(At(10));
        this.schedule.Reply(1);
        this.schedule.Start([Away(1)]);

        Assert.Null(this.schedule.Next(At(11)));
        Assert.Equal(1ul, this.schedule.Next(At(12.8)));
    }

    [Fact]
    public void SendsNothingWhileAReplyIsOpen()
    {
        this.schedule.Start([Away(1), Away(2)]);
        this.schedule.Next(At(10));

        Assert.Null(this.schedule.Next(At(10.9)));
        Assert.Equal(2ul, this.schedule.Next(At(11)));
    }

    [Fact]
    public void RetriesAnUnansweredFriendOnceAtTheEnd()
    {
        this.schedule.Start([Away(1), Away(2)]);
        Assert.Equal(1ul, this.schedule.Next(At(10)));
        Assert.Equal(2ul, this.schedule.Next(At(11)));
        this.schedule.Reply(2);
        Assert.Equal(1ul, this.schedule.Next(At(13.8)));

        Assert.Null(this.schedule.Next(At(14.8)));
        Assert.False(this.schedule.Running);
        Assert.Equal(1, this.schedule.Unanswered);
        Assert.Equal(2, this.schedule.Done);
    }

    [Fact]
    public void IgnoresAReplyItDidNotAskFor()
    {
        this.schedule.Start([Away(1), Away(2)]);
        this.schedule.Next(At(10));
        this.schedule.Reply(99);

        Assert.Equal(0, this.schedule.Done);
        Assert.Null(this.schedule.Next(At(10.5)));
    }

    [Fact]
    public void AStoppedQueueSendsNothingMore()
    {
        this.schedule.Start([Away(1), Away(2)]);
        this.schedule.Next(At(10));
        this.schedule.Stop();

        Assert.False(this.schedule.Running);
        Assert.Null(this.schedule.Next(At(60)));
    }

    [Fact]
    public void AnEmptyListIsNotRunning()
    {
        this.schedule.Start([]);

        Assert.False(this.schedule.Running);
    }

    [Fact]
    public void TheTimeLeftCountsDownBetweenChecks()
    {
        this.schedule.Start([Away(1), Away(2), Away(3)]);
        this.schedule.Next(At(10));
        Assert.Equal(At(5.6), this.schedule.Remaining(At(10)));
        this.schedule.Reply(1);

        Assert.Equal(At(4.6), this.schedule.Remaining(At(11)));
        this.schedule.Next(At(12.8));
        Assert.Equal(At(2.8), this.schedule.Remaining(At(12.8)));
    }

    [Fact]
    public void TheTimeLeftGrowsWhenChecksTakeLonger()
    {
        this.schedule.Start([Away(1), Away(2), Away(3)]);
        this.schedule.Next(At(10));
        this.schedule.Reply(1);
        this.schedule.Next(At(20));

        Assert.True(this.schedule.Remaining(At(20)) > At(4));
    }

    [Fact]
    public void AFullCheckStartsWithTheFriendsNobodyKnowsAbout()
    {
        this.schedule.Start([Away(1), Away(2, online: true), Unknown(3)]);

        Assert.Equal([3, 2, 1], this.AnswerEverything());
    }

    [Fact]
    public void FriendsInAGroupAreCheckedFirst()
    {
        FriendStatus unknown = new(1, false, false, false, Known: false);
        FriendStatus grouped = new(2, false, true, false, Grouped: true);
        FriendStatus groupedUnknown = new(3, false, false, false, Known: false, Grouped: true);

        this.schedule.Start([unknown, grouped, groupedUnknown]);
        Assert.Equal(3ul, this.schedule.Next(TimeSpan.Zero));

        this.schedule.StartGroups([unknown, grouped, groupedUnknown], gameIsAsking: false);
        Assert.Equal([3ul, 2, 1], this.schedule.NextGroup(new HashSet<ulong>(), StatusSchedule.GroupSize, TimeSpan.Zero));

        this.schedule.StartUnknown([unknown, groupedUnknown], TimeSpan.FromMinutes(1));
        Assert.Equal(3ul, this.schedule.Next(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void AnAutomaticCheckAsksOnlyAboutUnknownFriends()
    {
        this.schedule.StartUnknown([Away(1), Away(2, online: true), Unknown(3), Unknown(4) with { OtherWorld = false }, Unknown(5) with { Pending = true }], At(10));

        Assert.Equal([3, 4], this.AnswerEverything());
    }

    [Fact]
    public void AnAutomaticCheckLeavesOutFriendsTheServerJustKnewNothingAbout()
    {
        FriendStatus[] friends = [Unknown(1), Unknown(2)];
        this.schedule.StartUnknown(friends, At(10));
        this.schedule.Next(At(10));
        this.schedule.Reply(1, known: false);
        this.schedule.Next(At(12.8));
        this.schedule.Reply(2, known: true);

        this.schedule.StartUnknown(friends, At(300));
        Assert.Equal(1, this.schedule.Total);
        Assert.Equal(2ul, this.schedule.Next(At(300)));

        this.schedule.StartUnknown(friends, At(611));
        Assert.Equal(2, this.schedule.Total);
    }

    [Fact]
    public void AnAutomaticCheckLeavesOutFriendsWhoNeverGotAnAnswer()
    {
        this.schedule.StartUnknown([Unknown(1)], At(10));
        this.schedule.Next(At(10));
        this.schedule.Next(At(11));
        Assert.Null(this.schedule.Next(At(12)));

        this.schedule.StartUnknown([Unknown(1)], At(60));
        Assert.False(this.schedule.Running);
    }

    [Fact]
    public void AFriendYouClickIsAskedOnceWhenRepeatsAreOff()
    {
        this.schedule.Ask(7, mayRepeat: false);
        Assert.Equal(7ul, this.schedule.Next(At(0)));

        Assert.Null(this.schedule.Next(At(60)));
        Assert.False(this.schedule.Running);
        Assert.Equal(1, this.schedule.Unanswered);
    }

    [Fact]
    public void AFriendTheGameAskedAboutWithoutNewsIsAskedAgainLater()
    {
        FriendStatus[] friends = [Unknown(1) with { Answered = true }, Unknown(2)];
        this.schedule.StartUnknown(friends, At(10));
        Assert.Equal([2], this.AnswerEverything());

        this.schedule.StartUnknown([friends[0]], At(609));
        Assert.False(this.schedule.Running);

        this.schedule.StartUnknown([friends[0]], At(610));
        Assert.Equal(1ul, this.schedule.Next(At(610)));
    }

    [Fact]
    public void AskingAboutOneFriendGoesBeforeTheRestAndCountsOnce()
    {
        this.schedule.Start([Away(1), Away(2), Away(3)]);
        this.schedule.Next(At(10));
        this.schedule.Ask(3);
        this.schedule.Ask(3);
        this.schedule.Reply(1);

        Assert.Equal(3, this.schedule.Total);
        Assert.Equal(3ul, this.schedule.Next(At(12.8)));
    }

    [Fact]
    public void AskingAboutOneFriendWorksWithoutACheckAndKeepsThePace()
    {
        this.schedule.Start([Away(1)]);
        this.schedule.Next(At(10));
        this.schedule.Reply(1);
        this.schedule.Ask(7);

        Assert.Equal(1, this.schedule.Total);
        Assert.True(this.schedule.IsAsking(7));
        Assert.Null(this.schedule.Next(At(11)));
        Assert.Equal(7ul, this.schedule.Next(At(12.8)));
        Assert.True(this.schedule.IsAsking(7));
        this.schedule.Reply(7);
        Assert.False(this.schedule.IsAsking(7));
    }

    [Fact]
    public void KnowsWhetherAFriendYouAskedAboutIsStillOpen()
    {
        this.schedule.Start([Away(1)]);
        this.schedule.Next(At(10));
        Assert.False(this.schedule.IsAskingAnyone);

        this.schedule.Ask(7);
        Assert.True(this.schedule.IsAskingAnyone);
        this.schedule.Reply(1);
        this.schedule.Next(At(12.8));
        Assert.True(this.schedule.IsAskingAnyone);
        this.schedule.Reply(7);
        Assert.False(this.schedule.IsAskingAnyone);
    }

    [Fact]
    public void AFriendYouAskedAboutIsRetriedBeforeTheRest()
    {
        this.schedule.Start([Away(1), Away(2)]);
        this.schedule.Ask(2);

        Assert.Equal(2ul, this.schedule.Next(At(10)));
        Assert.Equal(2ul, this.schedule.Next(At(11)));
        Assert.Equal(1ul, this.schedule.Next(At(12)));
        Assert.Equal(1, this.schedule.Unanswered);
    }

    [Fact]
    public void KeepsThePaceWhenStartedAgainDuringACheck()
    {
        this.schedule.Start([Away(1), Away(2)]);
        this.schedule.Next(At(0));

        this.schedule.Start([Away(1), Away(2)]);

        Assert.Null(this.schedule.Next(At(2.79)));
        Assert.Equal(1ul, this.schedule.Next(At(2.8)));
    }

    private static FriendStatus Unknown(ulong id) => new(id, Online: false, OtherWorld: true, Pending: false, Known: false);

    private static FriendStatus Away(ulong id, bool online = false) => new(id, online, OtherWorld: true, Pending: false);

    private static TimeSpan At(double seconds) => TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));

    private List<ulong> AnswerEverything()
    {
        var asked = new List<ulong>();
        for (var now = At(10); this.schedule.Running; now += this.schedule.Wait(now))
        {
            if (this.schedule.Next(now) is not { } id)
                continue;
            asked.Add(id);
            this.schedule.Reply(id);
        }

        return asked;
    }
}

using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class GroupScheduleTests
{
    private const int Ready = StatusSchedule.GroupSize;
    [Fact]
    public void AFriendWithoutNewsFromAGroupIsNotAskedAgainSoon()
    {
        this.schedule.StartGroups([Unknown(1)], gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        this.schedule.Reply(1, known: false);

        this.schedule.StartUnknown([Unknown(1)], At(5));

        Assert.False(this.schedule.Running);
    }

    [Fact]
    public void WaitingForTheGamesTimerAfterALoginDoesNotCountAsAStall()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        for (var second = 0; second <= 45; second++)
        {
            Assert.Empty(this.schedule.NextGroup(NothingQueued, free: 0, At(second)));
            Assert.False(this.schedule.IsSlow(At(second)));
        }

        Assert.True(this.schedule.InGroups);
        Assert.Equal(10, this.schedule.NextGroup(NothingQueued, Ready, At(46)).Count);
    }

    private static readonly HashSet<ulong> NothingQueued = [];

    private readonly StatusSchedule schedule = new();

    [Fact]
    public void HandsOverTenAtATimeWithUnknownFriendsFirst()
    {
        this.schedule.StartGroups([.. Away(1, 12), Unknown(50)], gameIsAsking: false);

        Assert.Equal([50, 1, 2, 3, 4, 5, 6, 7, 8, 9], this.schedule.NextGroup(NothingQueued, Ready, At(0)));
        Assert.Equal(13, this.schedule.Total);
        Assert.Null(this.schedule.Next(At(0)));
    }

    [Fact]
    public void HandsOverNothingUntilTheGameIsReady()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        var first = this.schedule.NextGroup(NothingQueued, Ready, At(0));

        Assert.Empty(this.schedule.NextGroup(first.ToHashSet(), free: 0, At(5)));
    }

    [Fact]
    public void FillsUpAGroupTheGameAlreadyStarted()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);

        Assert.Equal([1, 2, 3], this.schedule.NextGroup(NothingQueued, free: 3, At(0)));
    }

    [Fact]
    public void ProgressFollowsTheAnswers()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(0)));

        Assert.Equal(10, this.schedule.Done);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(10)));
        Assert.False(this.schedule.Running);
        Assert.Equal(0, this.schedule.Unanswered);
    }

    [Fact]
    public void TheTimeLeftCountsDownBetweenGroups()
    {
        this.schedule.StartGroups(Away(1, 30), gameIsAsking: false);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(0)));
        Assert.Equal(At(20), this.schedule.Remaining(At(0)));

        this.schedule.NextGroup(NothingQueued, free: 0, At(0));
        Assert.Equal(At(20), this.schedule.Remaining(At(0)));
        Assert.Equal(At(16), this.schedule.Remaining(At(4)));
        Assert.False(this.schedule.IsSlow(At(4)));
    }

    [Fact]
    public void TheTimeLeftFollowsGroupsThatTakeLonger()
    {
        this.schedule.StartGroups(Away(1, 40), gameIsAsking: false);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(0)));
        this.schedule.NextGroup(NothingQueued, free: 0, At(0));
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(18)));
        this.schedule.NextGroup(NothingQueued, free: 0, At(18));

        Assert.True(this.schedule.Remaining(At(18)) > At(20));
    }

    [Fact]
    public void ALateAnswerShowsTheTimeItTakesOneByOneUntilAnswersComeBack()
    {
        this.schedule.StartGroups(Away(1, 40), gameIsAsking: false);
        var queued = this.schedule.NextGroup(NothingQueued, Ready, At(0)).ToHashSet();
        Assert.Equal(At(30), this.schedule.Remaining(At(0)));

        this.schedule.NextGroup(queued, free: 0, At(4));
        Assert.True(this.schedule.IsSlow(At(4)));
        Assert.Equal(At(26 + (40 * 2.8)), this.schedule.Remaining(At(4)));

        this.Answer(queued);
        this.schedule.NextGroup(NothingQueued, free: 0, At(5));
        Assert.False(this.schedule.IsSlow(At(5)));
        Assert.InRange(this.schedule.Remaining(At(5)), At(25), At(35));
    }

    [Fact]
    public void TheTimeLeftStaysLongAfterGroupsFail()
    {
        this.schedule.StartGroups(Away(1, 40), gameIsAsking: false);
        for (var time = 0; time <= 30; time += 10)
            this.schedule.NextGroup(NothingQueued, Ready, At(time));
        this.schedule.Next(At(30));

        Assert.False(this.schedule.InGroups);
        Assert.Equal(At(39 * 2.8), this.schedule.Remaining(At(30)));
    }

    [Fact]
    public void ANewStartRightAfterStopIsNotCalledSlow()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        this.schedule.Stop();
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, free: 0, At(1));

        Assert.False(this.schedule.IsSlow(At(9)));
        Assert.Equal(At(11), this.schedule.Remaining(At(9)));
    }

    [Fact]
    public void WaitingForTheGamesOwnGroupIsNotCalledSlow()
    {
        this.schedule.StartGroups([Unknown(1), Unknown(2)], gameIsAsking: true);
        this.schedule.NextGroup(new HashSet<ulong> { 1, 2 }, free: 0, At(0));

        Assert.False(this.schedule.IsSlow(At(10)));
        Assert.Equal(At(4), this.schedule.Remaining(At(6)));
    }

    [Fact]
    public void FriendsWithoutAnAnswerAreAskedOneByOneAfterTheGroups()
    {
        this.schedule.StartGroups(Away(1, 11), gameIsAsking: false);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(0)).Where(id => id != 4));
        Assert.Null(this.schedule.Next(At(5)));
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(10)));
        Assert.True(this.schedule.Running);

        Assert.Empty(this.schedule.NextGroup(NothingQueued, Ready, At(11)));
        Assert.False(this.schedule.InGroups);
        Assert.Equal(4ul, this.schedule.Next(At(11)));
    }

    [Fact]
    public void StalledGroupsGoBackToOneByOneStartingWithTheQueuedOnes()
    {
        this.schedule.StartGroups(Away(1, 12), gameIsAsking: false);
        var queued = this.schedule.NextGroup(NothingQueued, Ready, At(0)).ToHashSet();

        this.schedule.NextGroup(queued, free: 0, At(29));
        Assert.True(this.schedule.InGroups);
        this.schedule.NextGroup(queued, free: 0, At(30));
        Assert.False(this.schedule.InGroups);
        Assert.Equal(12, this.schedule.Total);
        Assert.Equal(1ul, this.schedule.Next(At(30)));
    }

    [Fact]
    public void GroupsThatNeverGetAnAnswerAreAStallToo()
    {
        this.schedule.StartGroups(Away(1, 100), gameIsAsking: false);
        for (var time = 0; time <= 30; time += 10)
            this.schedule.NextGroup(NothingQueued, Ready, At(time));

        Assert.False(this.schedule.InGroups);
    }

    [Fact]
    public void AsksNobodyTwiceWhileTheGameIsAsking()
    {
        this.schedule.StartGroups([Unknown(1) with { Answered = true }, Unknown(2), Unknown(3), Unknown(4)], gameIsAsking: true);

        Assert.Equal(3, this.schedule.Total);
        Assert.Equal([4], this.schedule.NextGroup(new HashSet<ulong> { 2, 3 }, Ready, At(0)));
        this.Answer([2, 3, 4]);
        Assert.False(this.schedule.Running);
    }

    [Fact]
    public void AFriendYouAskAboutGoesFirstAndLeavesTheGroups()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        this.schedule.Ask(15);

        Assert.Equal(20, this.schedule.Total);
        Assert.Equal(15ul, this.schedule.Next(At(0)));
        this.schedule.Reply(15);
        Assert.DoesNotContain(15ul, this.schedule.NextGroup(NothingQueued, Ready, At(10)));
    }

    [Fact]
    public void AGroupAnswerAlsoCountsForAFriendYouAskedAbout()
    {
        this.schedule.StartGroups(Away(1, 2), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        this.schedule.Ask(1);
        this.Answer([1, 2]);

        Assert.False(this.schedule.Running);
        Assert.Null(this.schedule.Next(At(1)));
    }

    [Fact]
    public void LooksAtTheQueueOftenButNeverEveryFrame()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        Assert.Equal(TimeSpan.FromSeconds(0.5), this.schedule.Wait(At(0)));

        this.schedule.Ask(1);
        this.schedule.Next(At(0));
        Assert.Equal(TimeSpan.FromSeconds(0.5), this.schedule.Wait(At(0)));
    }

    [Fact]
    public void TellsWhoTheGroupsWillStillAsk()
    {
        this.schedule.StartGroups(Away(1, 12), gameIsAsking: false);
        this.Answer(this.schedule.NextGroup(NothingQueued, Ready, At(0)).Take(9));
        Assert.Equal([10ul, 11ul, 12ul], this.schedule.StillInGroups.Order().ToArray());

        this.schedule.Start(Away(1, 12));
        Assert.Empty(this.schedule.StillInGroups);
    }

    [Fact]
    public void StoppingForgetsTheGroups()
    {
        this.schedule.StartGroups(Away(1, 20), gameIsAsking: false);
        this.schedule.NextGroup(NothingQueued, Ready, At(0));
        this.schedule.Stop();

        Assert.False(this.schedule.Running);
        Assert.Empty(this.schedule.NextGroup(NothingQueued, Ready, At(10)));
        this.schedule.Start(Away(1, 1));
        Assert.Equal(1ul, this.schedule.Next(At(10)));
    }

    private static FriendStatus[] Away(int first, int last) =>
        [.. Enumerable.Range(first, last - first + 1).Select(id => new FriendStatus((ulong)id, Online: false, OtherWorld: true, Pending: false))];

    private static FriendStatus Unknown(ulong id) => new(id, Online: false, OtherWorld: true, Pending: false, Known: false);

    private static TimeSpan At(double seconds) => TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));

    private void Answer(IEnumerable<ulong> ids)
    {
        foreach (var id in ids)
            this.schedule.Reply(id);
    }
}

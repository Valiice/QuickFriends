using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class GroupCheckWaitTests
{
    private readonly GroupCheckWait wait = new();

    [Fact]
    public void NothingQueuedMeansNoWait()
    {
        Assert.False(this.wait.IsNeeded(queued: 0, unanswered: 50, At(10)));
    }

    [Fact]
    public void WaitsAsLongAsAnswersKeepComing()
    {
        for (var group = 0; group < 20; group++)
            Assert.True(this.wait.IsNeeded(queued: 200 - (group * 10), unanswered: 200 - (group * 10), At(group * 10)));

        Assert.False(this.wait.IsNeeded(queued: 0, unanswered: 0, At(200)));
    }

    [Fact]
    public void SurvivesOneGroupWithoutAnAnswer()
    {
        this.wait.IsNeeded(queued: 30, unanswered: 30, At(10));

        Assert.True(this.wait.IsNeeded(queued: 30, unanswered: 30, At(29)));
        Assert.True(this.wait.IsNeeded(queued: 20, unanswered: 20, At(31)));
        Assert.True(this.wait.IsNeeded(queued: 20, unanswered: 20, At(60)));
    }

    [Fact]
    public void GivesUpWhenTheQueueOnlyShrinksWithoutAnswers()
    {
        this.wait.IsNeeded(queued: 200, unanswered: 200, At(10));

        Assert.True(this.wait.IsNeeded(queued: 180, unanswered: 200, At(39)));
        Assert.False(this.wait.IsNeeded(queued: 170, unanswered: 200, At(40)));
    }

    [Fact]
    public void LoadingTheListAgainDoesNotRestartTheWait()
    {
        this.wait.IsNeeded(queued: 50, unanswered: 50, At(10));
        this.wait.IsNeeded(queued: 50, unanswered: 50, At(40));

        Assert.False(this.wait.IsNeeded(queued: 50, unanswered: 50, At(45)));
    }

    [Fact]
    public void ANewLoginWaitsAgain()
    {
        this.wait.IsNeeded(queued: 10, unanswered: 10, At(10));
        this.wait.Reset();

        Assert.True(this.wait.IsNeeded(queued: 50, unanswered: 50, At(100)));
    }

    private static TimeSpan At(int seconds) => TimeSpan.FromSeconds(seconds);
}

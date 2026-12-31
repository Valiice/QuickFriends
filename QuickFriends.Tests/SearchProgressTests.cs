using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class SearchProgressTests
{
    [Fact]
    public void PlayersArriveInPagesUntilAllAreIn()
    {
        var progress = new SearchProgress();

        Assert.False(progress.Accept(SearchProgress.NoAnswerYet, 0));
        Assert.Equal(SearchProgress.NoAnswerYet, progress.Total);
        Assert.True(progress.Accept(11, 0));
        Assert.True(progress.Accept(11, 10));
        Assert.False(progress.IsComplete);
        Assert.True(progress.Accept(11, 11));
        Assert.True(progress.IsComplete);
        Assert.Equal(11, progress.Total);
    }

    [Fact]
    public void NobodyFoundIsAnAnswer()
    {
        var progress = new SearchProgress();

        Assert.True(progress.Accept(0, 0));
        Assert.True(progress.IsComplete);
    }

    [Fact]
    public void MorePlayersThanTheAnswerAreFromAnEarlierSearch()
    {
        var progress = new SearchProgress();

        Assert.False(progress.Accept(12, 52));
        Assert.False(progress.IsComplete);
        Assert.Equal(SearchProgress.NoAnswerYet, progress.Total);
        Assert.True(progress.Accept(12, 10));
        Assert.True(progress.Accept(12, 12));
        Assert.True(progress.IsComplete);
    }

    [Fact]
    public void AnotherSearchDoesNotTakeOurResultsAway()
    {
        var done = new SearchProgress();
        done.Accept(11, 11);
        Assert.False(done.Accept(0, 0));
        Assert.Equal(11, done.Total);

        var halfway = new SearchProgress();
        halfway.Accept(30, 20);
        Assert.False(halfway.Accept(3, 3));
        Assert.False(halfway.Accept(30, 30));
        Assert.Equal(30, halfway.Total);
        Assert.True(halfway.IsComplete);
    }

    [Fact]
    public void AnotherTotalIsAnotherSearch()
    {
        var progress = new SearchProgress();
        progress.Accept(30, 20);

        Assert.False(progress.Accept(50, 20));
        Assert.True(progress.IsComplete);
        Assert.Equal(30, progress.Total);
    }

    [Fact]
    public void WithoutATotalTheListGrowsUntilItStartsOver()
    {
        var progress = new SearchProgress();

        Assert.False(progress.Accept(null, 0));
        Assert.Equal(SearchProgress.NoAnswerYet, progress.Total);
        Assert.True(progress.Accept(null, 10));
        Assert.Equal(10, progress.Total);
        Assert.True(progress.Accept(null, 14));
        Assert.Equal(14, progress.Total);
        Assert.False(progress.Accept(null, 3));
        Assert.True(progress.IsComplete);
        Assert.Equal(14, progress.Total);
    }

    [Fact]
    public void AStoppedSearchTakesNothingMore()
    {
        var progress = new SearchProgress();
        progress.Accept(30, 20);
        progress.Stop();

        Assert.False(progress.Accept(30, 30));
        Assert.Equal(30, progress.Total);
    }
}

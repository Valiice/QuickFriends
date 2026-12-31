using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class SearchQueryTests
{
    private static readonly ushort[] Everywhere = [500, 502, 501];

    [Fact]
    public void NothingChosenSearchesEveryone()
    {
        var query = new SearchQuery();

        Assert.Equal(string.Empty, query.NameToSend);
        Assert.Equal(ulong.MaxValue, query.JobsToSend);
        Assert.Equal(1ul << 47, query.StatusesToSend);
        Assert.Equal(0xFF, query.CompaniesToSend);
        Assert.Equal(0xFF, query.LanguagesToSend);
        Assert.Equal((1, 100), (query.LevelMin, query.LevelMax));
        Assert.Equal(Everywhere, query.LocationsToSend(Everywhere));
    }

    [Fact]
    public void ALastNameIsMarkedWithASpace()
    {
        Assert.Equal("Li", new SearchQuery { Name = " Li " }.NameToSend);
        Assert.Equal(" Li", new SearchQuery { Name = "Li", ByLastName = true }.NameToSend);
        Assert.Equal(string.Empty, new SearchQuery { Name = "  ", ByLastName = true }.NameToSend);
    }

    [Fact]
    public void ChoicesAreSentAsChosen()
    {
        var query = new SearchQuery { Jobs = 0b101, Statuses = 1ul << 23, Companies = 0b0100, Languages = 0b0010 };
        query.Locations.Add(502);

        Assert.Equal(0b101ul, query.JobsToSend);
        Assert.Equal(1ul << 23, query.StatusesToSend);
        Assert.Equal(0b0100, query.CompaniesToSend);
        Assert.Equal(0b0010, query.LanguagesToSend);
        Assert.Equal([502], query.LocationsToSend(Everywhere));
    }

    [Fact]
    public void LevelsStayInRangeAndInOrder()
    {
        var query = new SearchQuery { LevelMin = 90, LevelMax = 20 };

        Assert.Equal((20, 90), query.LevelsToSend);
        Assert.Equal((1, 100), new SearchQuery { LevelMin = -5, LevelMax = 900 }.LevelsToSend);
    }

    [Fact]
    public void ResultTextTellsWaitingFromNobody()
    {
        Assert.Equal("Searching...", StatusText.Found(-1, 0));
        Assert.Equal("Nobody found", StatusText.Found(0, 0));
        Assert.Equal("1 player found", StatusText.Found(1, 1));
        Assert.Equal("11 players found, showing 10", StatusText.Found(11, 10));
        Assert.Equal("11 players found", StatusText.Found(11, 11));
    }
}

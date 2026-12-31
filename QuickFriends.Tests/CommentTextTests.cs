using System.Text;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class CommentTextTests
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("hello", 5)]
    [InlineData("exactly ten", 10)]
    [InlineData("\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9\u00e9", 20)]
    [InlineData("\u3042\u3042\u3042", 9)]
    public void KeepsWholeCharactersUpToTheLimit(string text, int bytes) =>
        Assert.Equal(bytes, CommentText.BytesToKeep(Encoding.UTF8.GetBytes(text), 10));

    [Theory]
    [InlineData("EU\r\rthe guy\r", "EU\n\nthe guy")]
    [InlineData("EU\r\nthe guy", "EU\nthe guy")]
    [InlineData("one line", "one line")]
    [InlineData("\r", "")]
    public void LinesOfTheGameShowAsLines(string game, string shown) => Assert.Equal(shown, CommentText.FromGame(game));

    [Fact]
    public void LinesGoBackTheWayTheGameWritesThem() => Assert.Equal("EU\r\rthe guy", CommentText.ToGame("EU\n\nthe guy\n"));

    [Theory]
    [InlineData("", 1)]
    [InlineData("one", 1)]
    [InlineData("one\n\nthree", 3)]
    [InlineData("1\n2\n3\n4\n5\n6", 4)]
    public void TheBoxGrowsWithTheLinesUpToFour(string text, int lines) => Assert.Equal(lines, CommentText.VisibleLines(text));
}

using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class StatusTextTests
{
    [Theory]
    [InlineData("Limsa Lominsa", "Omega", true, "Limsa Lominsa")]
    [InlineData("", "Alpha", true, "Alpha")]
    [InlineData("", "", true, "Online")]
    [InlineData("", "Alpha", false, "Offline")]
    [InlineData("", "", false, "Status unknown")]
    public void SaysWhereAFriendIs(string place, string world, bool online, string expected) => Assert.Equal(expected, StatusText.Whereabouts(place, world, online));

    [Theory]
    [InlineData(1, 0, "1 friend")]
    [InlineData(2, 4, "2 friends")]
    [InlineData(187, 487, "187 friends, loaded in 0.5 s")]
    public void SaysHowTheListLoaded(int friends, long milliseconds, string expected) => Assert.Equal(expected, StatusText.Loaded(friends, milliseconds));

    [Theory]
    [InlineData(23, 94, 199, "23 / 94, about 4 min left")]
    [InlineData(80, 94, 39, "80 / 94, less than a minute left")]
    public void SaysHowFarTheCheckIs(int done, int total, int secondsLeft, string expected) =>
        Assert.Equal(expected, StatusText.Progress(done, total, TimeSpan.FromSeconds(secondsLeft)));

    [Theory]
    [InlineData(94, 0, "Checked 94 of 94.")]
    [InlineData(94, 2, "Checked 92 of 94. The rest did not answer.")]
    public void SaysHowTheCheckEnded(int total, int unanswered, string expected) => Assert.Equal(expected, StatusText.Finished(total, unanswered));
}

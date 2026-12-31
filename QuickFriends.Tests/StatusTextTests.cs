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
    [InlineData(23, 94, 199, false, "23 / 94, about 3:19 left")]
    [InlineData(80, 94, 9, false, "80 / 94, about 0:09 left")]
    [InlineData(93, 94, 0, false, "93 / 94, almost done")]
    [InlineData(10, 94, 260, true, "10 / 94, about 4:20 left, the server is slow")]
    public void SaysHowFarTheCheckIs(int done, int total, int secondsLeft, bool isSlow, string expected) =>
        Assert.Equal(expected, StatusText.Progress(done, total, secondsLeft, isSlow));

    [Theory]
    [InlineData(94, 0, "Checked 94 of 94.")]
    [InlineData(94, 2, "Checked 92 of 94. The rest did not answer.")]
    public void SaysHowTheCheckEnded(int total, int unanswered, string expected) => Assert.Equal(expected, StatusText.Finished(total, unanswered));

    [Theory]
    [InlineData(-5, "Offline, just now")]
    [InlineData(59, "Offline, just now")]
    [InlineData(60, "Offline, 1 minute ago")]
    [InlineData(3599, "Offline, 59 minutes ago")]
    [InlineData(3600, "Offline, 1 hour ago")]
    [InlineData(86399, "Offline, 23 hours ago")]
    [InlineData(86400, "Offline, 1 day ago")]
    [InlineData(59 * 86400, "Offline, 59 days ago")]
    [InlineData(60 * 86400, "Offline, 2 months ago")]
    public void TellsHowLongAgoAFriendWasSeen(int seconds, string expected) =>
        Assert.Equal(expected, StatusText.LastSeen(TimeSpan.FromSeconds(seconds)));
}

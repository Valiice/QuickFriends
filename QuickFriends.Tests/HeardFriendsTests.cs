using System.Text;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class HeardFriendsTests
{
    private readonly HeardFriends heard = new();

    [Theory]
    [InlineData("Li Va has logged in.", true)]
    [InlineData("Online: Li Va", true)]
    [InlineData("Li Va's here", true)]
    [InlineData("Li Vaan has logged in.", false)]
    [InlineData("Oli Va has logged in.", false)]
    [InlineData("Oli Va and Li Va", true)]
    [InlineData("Li Vaan, Li Va", true)]
    [InlineData("li va", false)]
    [InlineData("Li", false)]
    [InlineData("", false)]
    [InlineData("ようこそLi Vaさん", true)]
    public void FindsAWholeNameWhateverTheWording(string line, bool found)
    {
        Assert.Equal(found, HeardFriends.IsNamedIn(Encoding.UTF8.GetBytes(line), "Li Va"u8));
    }

    [Fact]
    public void AnEmptyNameIsNeverFound()
    {
        Assert.False(HeardFriends.IsNamedIn("Li Va"u8, []));
    }

    [Fact]
    public void RemembersEachFriendOnceUntilTaken()
    {
        this.heard.Add(1);
        this.heard.Add(2);
        this.heard.Add(1);

        Assert.Equal([1ul, 2ul], this.heard.TakeDue(At(10)).Order().ToArray());
        Assert.Empty(this.heard.TakeDue(At(11)));
    }

    [Fact]
    public void AFriendHeardAgainWaitsAFewMinutesAndIsNotForgotten()
    {
        this.heard.Add(1);
        this.heard.TakeDue(At(10));
        this.heard.Add(1);

        Assert.Empty(this.heard.TakeDue(At(189)));
        Assert.Equal([1], this.heard.TakeDue(At(190)));
    }

    [Fact]
    public void ALogoutForgetsEverything()
    {
        this.heard.Add(1);
        this.heard.TakeDue(At(10));
        this.heard.Add(1);
        this.heard.Clear();
        Assert.Empty(this.heard.TakeDue(At(500)));

        this.heard.Add(1);
        Assert.Equal([1], this.heard.TakeDue(At(11)));
    }

    private static TimeSpan At(int seconds) => TimeSpan.FromSeconds(seconds);
}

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

        Assert.Equal([1ul, 2ul], this.Take(At(10)).Order().ToArray());
        Assert.Empty(this.Take(At(11)));
    }

    [Fact]
    public void AFriendHeardAgainWaitsAFewMinutesAndIsNotForgotten()
    {
        this.heard.Add(1);
        this.Take(At(10));
        this.heard.Add(1);

        Assert.Empty(this.Take(At(189)));
        Assert.Equal([1], this.Take(At(190)));
    }

    [Fact]
    public void ALogoutForgetsEverything()
    {
        this.heard.Add(1);
        this.Take(At(10));
        this.heard.Add(1);
        this.heard.Clear();
        Assert.Empty(this.Take(At(500)));

        this.heard.Add(1);
        Assert.Equal([1], this.Take(At(11)));
    }

    [Fact]
    public void AFreshListDropsFriendsWhoseRowItAlreadyFilled()
    {
        FriendStatus[] friends = [OnMyWorld(1), Away(2), OnMyWorld(3) with { Known = false }];
        this.heard.Add(1);
        this.heard.Add(2);
        this.heard.Add(3);
        this.heard.Add(99);

        Assert.Equal([2ul, 3ul], this.heard.TakeDue(friends, NoGroups, isFresh: true, At(10)).Order().ToArray());
        Assert.Empty(this.heard.TakeDue([Away(1), Away(99)], NoGroups, isFresh: true, At(500)));
    }

    [Fact]
    public void AnOldListKeepsAFriendOnMyWorldForTheNextLoad()
    {
        this.heard.Add(1);

        Assert.Empty(this.heard.TakeDue([OnMyWorld(1)], NoGroups, isFresh: false, At(10)));
        Assert.Equal([1ul], this.heard.TakeDue([Away(1)], NoGroups, isFresh: true, At(20)));
    }

    [Fact]
    public void LeavesFriendsToTheGroupsThatAskThemAnyway()
    {
        this.heard.Add(1);
        this.heard.Add(2);

        Assert.Equal([2ul], this.heard.TakeDue([Away(1), Away(2)], new HashSet<ulong> { 1 }, isFresh: false, At(10)));
        Assert.Empty(this.heard.TakeDue([Away(1), Away(2)], NoGroups, isFresh: false, At(500)));
    }

    [Fact]
    public void FriendsNotAskedYetAreDueAgainAfterStopping()
    {
        FriendStatus[] friends = [new(1, true, true, false), new(2, true, true, false)];
        var schedule = new StatusSchedule();
        this.heard.Add(1);
        this.heard.Add(2);
        foreach (var friend in this.heard.TakeDue(friends, new HashSet<ulong>(), isFresh: true, TimeSpan.Zero))
            schedule.Ask(friend);
        schedule.Next(TimeSpan.Zero);

        this.heard.PutBack(schedule.NotAskedYet);
        schedule.Stop();

        Assert.Equal([2], this.heard.TakeDue(friends, new HashSet<ulong>(), isFresh: true, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void PutsBackOnlyFriendsHeardInChat()
    {
        this.heard.PutBack([1]);

        Assert.Empty(this.heard.TakeDue([new(1, true, true, false)], new HashSet<ulong>(), isFresh: true, TimeSpan.Zero));
    }

    private static readonly HashSet<ulong> NoGroups = [];

    private static FriendStatus Away(ulong id) => new(id, Online: true, OtherWorld: true, Pending: false);

    private static FriendStatus OnMyWorld(ulong id) => new(id, Online: true, OtherWorld: false, Pending: false);

    private IReadOnlyList<ulong> Take(TimeSpan now) => this.heard.TakeDue([Away(1), Away(2)], NoGroups, isFresh: false, now);

    private static TimeSpan At(int seconds) => TimeSpan.FromSeconds(seconds);
}

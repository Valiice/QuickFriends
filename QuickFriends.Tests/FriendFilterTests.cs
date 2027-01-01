using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class FriendFilterTests
{
    private static readonly PersonRow Ada = new() { Name = "Ada", Number = 3, Since = 300, HomeWorld = "Zodiark", CurrentWorld = "Alpha", Place = "Limsa", FreeCompany = "BBB", Job = 24, Group = 2, Online = true };
    private static readonly PersonRow Bea = new() { Name = "Bea", Number = 1, Since = 100, HomeWorld = "Alpha", CurrentWorld = "Zodiark", Place = "Gridania", FreeCompany = "", Job = 0, Group = 0, Color = 5, OldNames = "Old Bea" };
    private static readonly PersonRow Cid = new() { Name = "cid", Number = 2, Since = 200, HomeWorld = "Lich", CurrentWorld = "Lich", Place = "", FreeCompany = "AAA", Job = 19, Group = 1, Color = 1, Note = "Raid healer" };

    [Theory]
    [InlineData(FriendSort.Oldest, "Bea,cid,Ada")]
    [InlineData(FriendSort.Newest, "Ada,cid,Bea")]
    [InlineData(FriendSort.Name, "Ada,Bea,cid")]
    [InlineData(FriendSort.HomeWorld, "Bea,cid,Ada")]
    [InlineData(FriendSort.CurrentWorld, "Ada,cid,Bea")]
    [InlineData(FriendSort.Location, "Bea,Ada,cid")]
    [InlineData(FriendSort.Company, "cid,Ada,Bea")]
    [InlineData(FriendSort.Job, "cid,Ada,Bea")]
    [InlineData(FriendSort.Group, "cid,Ada,Bea")]
    [InlineData(FriendSort.Color, "cid,Bea,Ada")]
    public void SortsWithBlanksLast(FriendSort sort, string expected) =>
        Assert.Equal(expected, Names(new FriendFilter { Sort = sort, OnlineFirst = false }));

    [Fact]
    public void PutsOnlineFriendsFirst() =>
        Assert.Equal("Ada,Bea,cid", Names(new FriendFilter { Sort = FriendSort.Oldest, OnlineFirst = true }));

    [Fact]
    public void PutsGroupsFirstInTheirOrder() =>
        Assert.Equal("cid,Ada,Bea", Names(new FriendFilter { Sort = FriendSort.Name, OnlineFirst = false, GroupsFirst = true }));

    [Fact]
    public void OnlineFriendsStayAboveGroupsThatAreOffline() =>
        Assert.Equal("Ada,Bea,cid", Names(new FriendFilter { OnlineFirst = true, GroupsFirst = true }, [Cid, Ada with { Group = 0 }, Bea with { Online = true }]));

    [Fact]
    public void AFriendRequestIsAlwaysOnTop() =>
        Assert.Equal("cid,Ada,Bea", Names(new FriendFilter { OnlineFirst = true, GroupsFirst = true }, [Ada with { Online = true, Group = 1 }, Bea, Cid with { Online = false, Group = 0, WantsToBeFriends = true }]));

    [Fact]
    public void AFriendRequestShowsWhateverGroupsArePicked() =>
        Assert.Equal("cid", Names(new FriendFilter { Groups = 0 }, [Ada, Cid with { WantsToBeFriends = true }]));

    [Fact]
    public void BreaksTiesByFriendNumber()
    {
        var filter = new FriendFilter { Sort = FriendSort.Job, OnlineFirst = false };

        Assert.Equal("Bea,cid,Ada", Names(filter, [Ada with { Job = 1 }, Cid with { Job = 1 }, Bea with { Job = 1 }]));
    }

    [Theory]
    [InlineData("CI", "cid")]
    [InlineData("  healer ", "cid")]
    [InlineData("zodiark", "Ada")]
    [InlineData("old bea", "Bea")]
    [InlineData("nobody", "")]
    public void SearchesNamesNotesAndHomeWorlds(string search, string expected) =>
        Assert.Equal(expected, Names(new FriendFilter { Search = search }));

    [Fact]
    public void ShowsSeveralGroupsAtOnce()
    {
        var filter = new FriendFilter { Sort = FriendSort.Name, Groups = (1 << 0) | (1 << 2) };

        Assert.Equal("Ada,Bea", Names(filter));
    }

    [Fact]
    public void ShowsNobodyWhenNoGroupIsPicked() => Assert.Equal(string.Empty, Names(new FriendFilter { Groups = 0 }));

    private static string Names(FriendFilter filter) => Names(filter, [Ada, Bea, Cid]);

    private static string Names(FriendFilter filter, IReadOnlyList<PersonRow> all)
    {
        List<PersonRow> visible = [new() { Name = "left over" }];
        filter.Apply(all, visible);
        return string.Join(',', visible.Select(f => f.Name));
    }
}

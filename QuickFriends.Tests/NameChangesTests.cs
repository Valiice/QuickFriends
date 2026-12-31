using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class NameChangesTests
{
    [Fact]
    public void ListsEachOldNameOnce() =>
        Assert.Equal("First Name, Second Name", Of(("New Name", 1), ("First Name", 1), ("Second Name", 1), ("First Name", 2))[("New Name", 1)]);

    [Fact]
    public void AMoveToAnotherWorldIsNotANameChange() =>
        Assert.Empty(Of(("Same Name", 2), ("Same Name", 1)));

    private static Dictionary<(string Name, uint World), string> Of((string, uint) now, params (string, uint)[] before) =>
        NameChanges.OldNames([(now, before)]);
}

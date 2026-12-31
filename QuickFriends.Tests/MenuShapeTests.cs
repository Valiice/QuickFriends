using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class MenuShapeTests
{
    [Fact]
    public void NamesFollowTheHeaderAndTheOffMarksFollowTheNames()
    {
        var menu = new MenuShape(3, 14, submenus: 0b100);

        Assert.Equal([8, 9, 10], new[] { MenuShape.NameAt(0), MenuShape.NameAt(1), MenuShape.NameAt(2) });
        Assert.Equal(11, menu.OffMarkAt(0));
        Assert.Equal(13, menu.OffMarkAt(2));
        Assert.False(menu.OpensSubmenu(1));
        Assert.True(menu.OpensSubmenu(2));
    }

    [Fact]
    public void WithoutOffMarksEverythingIsOn() => Assert.Null(new MenuShape(3, 11, submenus: 0).OffMarkAt(1));

    [Theory]
    [InlineData(0, 8)]
    [InlineData(5, 12)]
    [InlineData(-1, 8)]
    public void AnIncompleteMenuHasNoItems(int items, int values) => Assert.Equal(0, new MenuShape(items, values, submenus: 0).Items);
}

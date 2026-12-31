using System.Numerics;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public class PlacementTests
{
    private static readonly Vector2 Screen = new(1920, 1080);

    [Fact]
    public void AWindowThatIsNotCoveredStays() =>
        Assert.Null(Placement.Beside(new Box(1000, 200, 600, 600), new Box(100, 200, 400, 300), Screen));

    [Fact]
    public void TouchingEdgesDoNotCount() =>
        Assert.Null(Placement.Beside(new Box(500, 200, 600, 600), new Box(100, 200, 400, 300), Screen));

    [Theory]
    [InlineData(600, 300, 192, 300)]
    [InlineData(1100, 300, 1208, 300)]
    [InlineData(1100, 790, 1208, 780)]
    public void ACoveredWindowMovesToTheNearestSideWithRoom(float x, float y, float newX, float newY) =>
        Assert.Equal(new Vector2(newX, newY), Placement.Beside(new Box(600, 200, 600, 600), new Box(x, y, 400, 300), Screen));

    [Fact]
    public void WithoutRoomAtTheSidesItGoesBelow() =>
        Assert.Equal(new Vector2(500, 408), Placement.Beside(new Box(100, 0, 1720, 400), new Box(500, 200, 400, 300), Screen));

    [Fact]
    public void WithoutRoomAnywhereItGoesWhereMostOfItShows()
    {
        var window = new Box(300, 100, 1500, 900);

        var moved = Placement.Beside(window, new Box(700, 300, 500, 400), Screen);

        Assert.Equal(new Vector2(0, 0), moved);
    }
}

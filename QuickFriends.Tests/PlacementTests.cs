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
    public void ACoveredWindowMovesToTheNearestSideWithRoom(float x, float y, float newX, float newY) =>
        Assert.Equal(new Vector2(newX, newY), Placement.Beside(new Box(600, 200, 600, 600), new Box(x, y, 400, 300), Screen));

    [Fact]
    public void WithRoomOnOneSideOnlyItGoesThere() =>
        Assert.Equal(new Vector2(908, 300), Placement.Beside(new Box(300, 200, 600, 600), new Box(320, 300, 400, 300), Screen));

    [Theory]
    [InlineData(500, 400)]
    [InlineData(1110, 630)]
    public void WithoutRoomBesideItStays(float width, float height) =>
        Assert.Null(Placement.Beside(new Box(480, 200, 960, 700), new Box(400, 300, width, height), Screen));
}

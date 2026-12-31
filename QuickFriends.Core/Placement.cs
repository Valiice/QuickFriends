using System.Numerics;

namespace QuickFriends.Core;

public readonly record struct Box(float X, float Y, float Width, float Height)
{
    public bool Overlaps(Box other) =>
        this.X < other.X + other.Width && other.X < this.X + this.Width
        && this.Y < other.Y + other.Height && other.Y < this.Y + this.Height;
}

public static class Placement
{
    private const float Gap = 8;

    public static Vector2? Beside(Box cover, Box window, Vector2 screen)
    {
        if (!cover.Overlaps(window))
            return null;

        var left = cover.X - Gap - window.Width;
        var right = cover.X + cover.Width + Gap;
        var fitsLeft = left >= 0;
        var fitsRight = right + window.Width <= screen.X;
        if (!fitsLeft && !fitsRight)
            return null;

        var goLeft = fitsLeft && (!fitsRight || window.X - left <= right - window.X);
        return new Vector2(goLeft ? left : right, window.Y);
    }
}

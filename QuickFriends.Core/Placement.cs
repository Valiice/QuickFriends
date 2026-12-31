using System.Numerics;

namespace QuickFriends.Core;

public readonly record struct Box(float X, float Y, float Width, float Height)
{
    public float Overlap(Box other) =>
        Math.Max(Math.Min(this.X + this.Width, other.X + other.Width) - Math.Max(this.X, other.X), 0)
        * Math.Max(Math.Min(this.Y + this.Height, other.Y + other.Height) - Math.Max(this.Y, other.Y), 0);
}

public static class Placement
{
    private const float Gap = 8;

    public static Vector2? Beside(Box cover, Box window, Vector2 screen)
    {
        if (cover.Overlap(window) == 0)
            return null;

        float[] across = [window.X, cover.X - Gap - window.Width, cover.X + cover.Width + Gap];
        float[] down = [window.Y, cover.Y - Gap - window.Height, cover.Y + cover.Height + Gap];
        var best = across
            .SelectMany(x => down, (x, y) => window with { X = Fit(x, window.Width, screen.X), Y = Fit(y, window.Height, screen.Y) })
            .OrderBy(cover.Overlap)
            .ThenBy(place => Math.Abs(place.X - window.X) + Math.Abs(place.Y - window.Y))
            .First();
        return new Vector2(best.X, best.Y);
    }

    private static float Fit(float start, float size, float room) => Math.Max(Math.Min(start, room - size), 0);
}

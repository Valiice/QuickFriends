using System.Globalization;

namespace QuickFriends.Core;

public static class StatusText
{
    private const int ShortestShownMilliseconds = 50;

    public static string Whereabouts(string place, string world, bool online)
    {
        if (place.Length > 0)
            return place;
        if (online)
            return world.Length == 0 ? "Online" : world;
        return world.Length == 0 ? "Status unknown" : "Offline";
    }

    public static string Loaded(int friends, long milliseconds)
    {
        var count = friends == 1 ? "1 friend" : $"{friends} friends";
        return milliseconds < ShortestShownMilliseconds ? count : string.Create(CultureInfo.InvariantCulture, $"{count}, loaded in {milliseconds / 1000.0:0.0} s");
    }

    public static string Progress(int done, int total, int secondsLeft, bool isSlow)
    {
        var left = secondsLeft <= 0 ? "almost done" : $"about {secondsLeft / 60}:{secondsLeft % 60:00} left";
        return $"{done} / {total}, {left}{(isSlow ? ", the server is slow" : string.Empty)}";
    }

    public static string Found(int total, int shown) => total switch
    {
        < 0 => "Searching...",
        0 => "Nobody found",
        _ => $"{total} {(total == 1 ? "player" : "players")} found{(shown < total ? $", showing {shown}" : string.Empty)}",
    };

    public static string Finished(int total, int unanswered) =>
        $"Checked {total - unanswered} of {total}.{(unanswered == 0 ? string.Empty : " The rest did not answer.")}";
}

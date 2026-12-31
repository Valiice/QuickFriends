using System.Globalization;

namespace QuickFriends.Core;

public static class StatusText
{
    private const int ShortestShownMilliseconds = 50;
    private const int DaysPerMonth = 30;
    private const int FewestShownMonths = 2;

    public static string Whereabouts(string place, string world, bool online)
    {
        if (place.Length > 0)
            return place;
        if (online)
            return world.Length == 0 ? "Online" : world;
        return world.Length == 0 ? "Status unknown" : "Offline";
    }

    public static string LastSeen(TimeSpan ago) => ago switch
    {
        { TotalMinutes: < 1 } => "Offline, just now",
        { TotalHours: < 1 } => Ago(ago.Minutes, "minute"),
        { TotalDays: < 1 } => Ago(ago.Hours, "hour"),
        { TotalDays: < DaysPerMonth * FewestShownMonths } => Ago(ago.Days, "day"),
        _ => Ago(ago.Days / DaysPerMonth, "month"),
    };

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

    private static string Ago(int count, string unit) => $"Offline, {count} {unit}{(count == 1 ? string.Empty : "s")} ago";
}

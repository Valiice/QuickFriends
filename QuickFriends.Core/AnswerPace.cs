namespace QuickFriends.Core;

public sealed class AnswerPace(TimeSpan usual)
{
    private const int UsualWeight = 3;
    private static readonly TimeSpan LateAfter = TimeSpan.FromSeconds(3);

    private TimeSpan measured;
    private int steps;
    private TimeSpan? last;
    private TimeSpan? asked;

    public void Begin(TimeSpan now, bool answerIsDue)
    {
        this.measured = TimeSpan.Zero;
        this.steps = 0;
        var start = answerIsDue ? now - usual : now;
        this.last = new[] { start, this.last ?? start, this.asked ?? start }.Max();
    }

    public void Ask(TimeSpan now) => this.asked = now;

    public void Step(TimeSpan now)
    {
        this.measured += now - this.last ?? usual;
        this.steps++;
        this.last = now;
    }

    public bool IsLate(TimeSpan now) => now - this.last > usual + LateAfter;

    public TimeSpan Left(int stepsLeft, TimeSpan now)
    {
        if (stepsLeft == 0)
            return TimeSpan.Zero;

        var since = now - this.last ?? TimeSpan.Zero;
        var average = this.Average(TimeSpan.Zero, 0);
        if (since > average)
            average = this.Average(since, 1);
        return (average * stepsLeft) - (since < average ? since : average);
    }

    private TimeSpan Average(TimeSpan extra, int extraSteps)
    {
        var average = ((usual * UsualWeight) + this.measured + extra) / (UsualWeight + this.steps + extraSteps);
        return average > usual ? average : usual;
    }
}

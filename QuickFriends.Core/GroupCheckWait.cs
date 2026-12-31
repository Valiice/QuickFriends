namespace QuickFriends.Core;

public sealed class GroupCheckWait
{
    // The game sends one group every 10 s and forgets an unanswered one 10 s later.
    private static readonly TimeSpan StallTime = TimeSpan.FromSeconds(30);

    private int? fewestUnanswered;
    private TimeSpan lastProgress;

    public bool IsNeeded(int queued, int unanswered, TimeSpan now)
    {
        if (this.fewestUnanswered is not { } fewest || unanswered < fewest)
        {
            this.fewestUnanswered = unanswered;
            this.lastProgress = now;
        }

        return queued > 0 && now - this.lastProgress < StallTime;
    }

    public TimeSpan Left(TimeSpan now) => this.lastProgress + StallTime - now;

    public void Reset() => this.fewestUnanswered = null;
}

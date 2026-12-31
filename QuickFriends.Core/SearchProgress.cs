namespace QuickFriends.Core;

public sealed class SearchProgress
{
    public const int NoAnswerYet = -1;

    private int received;

    public int Total { get; private set; } = NoAnswerYet;

    public bool IsComplete { get; private set; }

    public void Stop() => this.IsComplete = true;

    // The game has one result list for everyone, so another plugin or the game's own window can start over in it.
    public bool Accept(int? total, int count)
    {
        if (this.IsComplete || total == NoAnswerYet || count > total || (total == null && count == 0 && this.received == 0))
            return false;
        if (count < this.received || (total != null && this.Total != NoAnswerYet && total != this.Total))
        {
            this.Stop();
            return false;
        }

        this.Total = total ?? count;
        this.received = count;
        this.IsComplete = count >= total;
        return true;
    }
}

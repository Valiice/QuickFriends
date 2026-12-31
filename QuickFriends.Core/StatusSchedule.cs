namespace QuickFriends.Core;

public readonly record struct FriendStatus(ulong ContentId, bool Online, bool OtherWorld, bool Pending, bool Known = true, bool Answered = false);

public sealed class StatusSchedule
{
    // The server answers about one check per 2.5 s and drops the rest.
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(2.8);
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(1);

    // Asking again soon does not help when the server had nothing to say, as with deleted characters.
    private static readonly TimeSpan NoNewsTime = TimeSpan.FromMinutes(10);

    private readonly Queue<ulong> urgent = [];
    private readonly List<ulong> waiting = [];
    private readonly HashSet<ulong> retried = [];
    private readonly Dictionary<ulong, TimeSpan> noNews = [];
    private ulong? open;
    private bool openIsUrgent;
    private TimeSpan openSince;
    private TimeSpan? lastAnsweredAt;

    public int Total { get; private set; }

    public int Unanswered { get; private set; }

    public int Done => this.Total - this.Left;

    public bool Running => this.Left > 0;

    public TimeSpan Remaining => Pace * this.Left;

    private int Left => this.urgent.Count + this.waiting.Count + (this.open is null ? 0 : 1);

    public void Start(IEnumerable<FriendStatus> friends) =>
        this.Fill(friends.Where(f => f.OtherWorld || !f.Known).OrderBy(f => f.Known).ThenByDescending(f => f.Online));

    public void StartUnknown(IReadOnlyCollection<FriendStatus> friends, TimeSpan now)
    {
        foreach (var friend in friends.Where(f => f.Answered && !f.Known))
            this.noNews.TryAdd(friend.ContentId, now);
        this.Fill(friends.Where(f => !f.Known && !this.HadNoNews(f.ContentId, now)));
    }

    public void Stop()
    {
        this.urgent.Clear();
        this.waiting.Clear();
        this.retried.Clear();
        this.open = null;
        this.Total = 0;
        this.Unanswered = 0;
    }

    public TimeSpan Wait(TimeSpan now)
    {
        var due = this.open is null ? this.lastAnsweredAt + Pace : this.openSince + ReplyTimeout;
        return due > now ? due.Value - now : TimeSpan.Zero;
    }

    public ulong? Next(TimeSpan now)
    {
        if (this.open is { } unanswered && this.Wait(now) == TimeSpan.Zero)
            this.GiveUpOn(unanswered);
        if (this.open is not null || this.Left == 0 || this.Wait(now) > TimeSpan.Zero)
            return null;

        this.openIsUrgent = this.urgent.TryDequeue(out var next);
        if (!this.openIsUrgent)
        {
            next = this.waiting[0];
            this.waiting.RemoveAt(0);
        }

        this.open = next;
        this.openSince = now;
        return this.open;
    }

    public void Ask(ulong contentId)
    {
        if (this.IsAsking(contentId))
            return;
        if (this.open == contentId)
        {
            this.openIsUrgent = true;
            return;
        }

        if (!this.Running)
            this.Stop();
        if (!this.waiting.Remove(contentId))
            this.Total++;
        this.urgent.Enqueue(contentId);
    }

    public bool IsAsking(ulong contentId) => (this.openIsUrgent && this.open == contentId) || this.urgent.Contains(contentId);

    public void Reply(ulong contentId, bool known = true)
    {
        if (this.open != contentId)
            return;

        this.lastAnsweredAt = this.openSince;
        this.open = null;
        if (known)
            this.noNews.Remove(contentId);
        else
            this.noNews[contentId] = this.openSince;
    }

    private bool HadNoNews(ulong contentId, TimeSpan now) =>
        this.noNews.TryGetValue(contentId, out var asked) && now - asked < NoNewsTime;

    private void GiveUpOn(ulong contentId)
    {
        this.open = null;
        if (this.retried.Add(contentId))
        {
            if (this.openIsUrgent)
                this.urgent.Enqueue(contentId);
            else
                this.waiting.Add(contentId);
            return;
        }

        this.Unanswered++;
        this.noNews[contentId] = this.openSince;
    }

    private void Fill(IEnumerable<FriendStatus> friends)
    {
        this.Stop();
        this.waiting.AddRange(friends.Where(f => !f.Pending).Select(f => f.ContentId));
        this.Total = this.waiting.Count;
    }
}

namespace QuickFriends.Core;

public readonly record struct FriendStatus(ulong ContentId, bool Online, bool OtherWorld, bool Pending, bool Known = true, bool Answered = false, bool Grouped = false);

public sealed class StatusSchedule
{
    public const int GroupSize = 10;

    // The server answers about one check per 2.5 s and drops the rest.
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(2.8);
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan GroupPace = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan GroupPoll = TimeSpan.FromSeconds(0.5);

    // Asking again soon does not help when the server had nothing to say, as with deleted characters.
    private static readonly TimeSpan NoNewsTime = TimeSpan.FromMinutes(10);

    private readonly List<ulong> urgent = [];
    private readonly List<ulong> waiting = [];
    private readonly List<ulong> inGroup = [];
    private readonly List<ulong> missed = [];
    private readonly GroupCheckWait groupWait = new();
    private readonly AnswerPace groupPace = new(GroupPace);
    private readonly AnswerPace singlePace = new(Pace);
    private readonly HashSet<ulong> retried = [];
    private readonly Dictionary<ulong, TimeSpan> noNews = [];
    private ulong? open;
    private bool openIsUrgent;
    private bool groupsBegan;
    private bool singlesBegan;
    private bool groupAnswered;
    private TimeSpan openSince;
    private TimeSpan? lastAnsweredAt;
    private TimeSpan groupsCheckedAt;

    public int Total { get; private set; }

    public int Unanswered { get; private set; }

    public int Done => this.Total - this.Left;

    public bool Running => this.Left > 0;

    public bool IsAskingAnyone => this.urgent.Count > 0 || (this.openIsUrgent && this.open is not null);

    public IReadOnlyCollection<ulong> NotAskedYet => this.urgent;

    public bool InGroups { get; private set; }

    public IEnumerable<ulong> StillInGroups => this.InGroups ? this.waiting.Concat(this.inGroup) : [];

    private int Left => this.urgent.Count + this.waiting.Count + this.inGroup.Count + this.missed.Count + (this.open is null ? 0 : 1);

    public TimeSpan Remaining(TimeSpan now)
    {
        if (!this.InGroups)
            return this.singlePace.Left(this.urgent.Count + this.waiting.Count, now);

        var grouped = this.waiting.Count + this.inGroup.Count;
        var oneByOne = Pace * (this.urgent.Count + this.missed.Count);
        return oneByOne + (this.IsSlow(now)
            ? this.groupWait.Left(now) + (Pace * grouped)
            : this.groupPace.Left(GroupsLeft(grouped) + (this.groupAnswered && grouped > 0 ? 1 : 0), now));
    }

    public bool IsSlow(TimeSpan now) => this.InGroups && !this.groupAnswered && this.groupPace.IsLate(now);

    public void Start(IEnumerable<FriendStatus> friends) =>
        this.Fill(friends.Where(f => f.OtherWorld || !f.Known).OrderByDescending(f => f.Grouped).ThenBy(f => f.Known).ThenByDescending(f => f.Online));

    public void StartGroups(IEnumerable<FriendStatus> friends, bool gameIsAsking)
    {
        this.Start(friends.Where(f => !gameIsAsking || !f.Answered));
        this.InGroups = true;
    }

    public void StartUnknown(IReadOnlyCollection<FriendStatus> friends, TimeSpan now)
    {
        foreach (var friend in friends.Where(f => f.Answered && !f.Known))
            this.noNews.TryAdd(friend.ContentId, now);
        this.Fill(friends.Where(f => !f.Known && !this.HadNoNews(f.ContentId, now)).OrderByDescending(f => f.Grouped));
    }

    public void Stop()
    {
        this.urgent.Clear();
        this.waiting.Clear();
        this.inGroup.Clear();
        this.missed.Clear();
        this.groupWait.Reset();
        this.InGroups = false;
        this.groupsBegan = false;
        this.singlesBegan = false;
        this.groupAnswered = false;
        this.retried.Clear();
        if (this.open is not null)
            this.lastAnsweredAt = this.openSince;
        this.open = null;
        this.Total = 0;
        this.Unanswered = 0;
    }

    public TimeSpan Wait(TimeSpan now)
    {
        var wait = this.WaitForOne(now);
        return this.InGroups && (wait == TimeSpan.Zero || wait > GroupPoll) ? GroupPoll : wait;
    }

    public IReadOnlyList<ulong> NextGroup(IReadOnlySet<ulong> queued, int free, TimeSpan now)
    {
        if (!this.InGroups)
            return [];

        if (!this.groupsBegan)
            this.groupPace.Begin(now, answerIsDue: queued.Count == 0);

        // After a login the game's timer can hold the first group back longer than a stall.
        if (!this.groupsBegan && free == 0 && queued.Count == 0)
            return [];

        this.groupsBegan = true;
        this.groupsCheckedAt = now;
        if (this.groupAnswered)
            this.groupPace.Step(now);
        this.groupAnswered = false;

        this.missed.AddRange(this.inGroup.Where(id => !queued.Contains(id)));
        this.inGroup.RemoveAll(id => !queued.Contains(id));
        this.inGroup.AddRange(this.waiting.Where(queued.Contains));
        this.waiting.RemoveAll(queued.Contains);

        var left = this.waiting.Count + this.inGroup.Count;
        if (!this.groupWait.IsNeeded(left, left + this.missed.Count, now))
        {
            this.LeaveGroups();
            return [];
        }

        var next = this.waiting.Take(free).ToList();
        this.waiting.RemoveRange(0, next.Count);
        this.inGroup.AddRange(next);
        if (next.Count > 0)
            this.groupPace.Ask(now);
        return next;
    }

    public ulong? Next(TimeSpan now)
    {
        if (this.open is { } unanswered && this.WaitForOne(now) == TimeSpan.Zero)
            this.GiveUpOn(unanswered);
        var next = this.urgent.Count > 0 || this.InGroups ? this.urgent : this.waiting;
        if (this.open is not null || next.Count == 0 || this.WaitForOne(now) > TimeSpan.Zero)
            return null;

        this.openIsUrgent = next == this.urgent;
        this.open = next[0];
        next.RemoveAt(0);
        this.openSince = now;
        if (!this.InGroups)
            this.StepOneByOne(now);
        return this.open;
    }

    public void Ask(ulong contentId, bool mayRepeat = true)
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
        if (!this.TakeOut(contentId))
            this.Total++;
        if (!mayRepeat)
            this.retried.Add(contentId);
        this.urgent.Add(contentId);
    }

    public bool IsAsking(ulong contentId) => (this.openIsUrgent && this.open == contentId) || this.urgent.Contains(contentId);

    public void Reply(ulong contentId, bool known = true)
    {
        if (this.open != contentId)
        {
            if (this.TakeOut(contentId) || this.urgent.Remove(contentId))
            {
                this.RememberNews(contentId, known, this.groupsCheckedAt);
                this.groupAnswered = true;
            }

            return;
        }

        this.lastAnsweredAt = this.openSince;
        this.open = null;
        this.RememberNews(contentId, known, this.openSince);
    }

    private static int GroupsLeft(int friends) => (friends + GroupSize - 1) / GroupSize;

    private void RememberNews(ulong contentId, bool known, TimeSpan askedAt)
    {
        if (known)
            this.noNews.Remove(contentId);
        else
            this.noNews[contentId] = askedAt;
    }

    private TimeSpan WaitForOne(TimeSpan now)
    {
        var due = this.open is null ? this.lastAnsweredAt + Pace : this.openSince + ReplyTimeout;
        return due > now ? due.Value - now : TimeSpan.Zero;
    }

    private void StepOneByOne(TimeSpan now)
    {
        if (!this.singlesBegan)
            this.singlePace.Begin(now, answerIsDue: true);
        this.singlesBegan = true;
        this.singlePace.Step(now);
    }

    private bool TakeOut(ulong contentId) =>
        this.waiting.Remove(contentId) || this.inGroup.Remove(contentId) || this.missed.Remove(contentId);

    private void LeaveGroups()
    {
        this.InGroups = false;
        // The game repeats a group that failed until each of its friends has an answer, so those go first.
        this.waiting.InsertRange(0, this.inGroup);
        this.waiting.AddRange(this.missed);
        this.missed.Clear();
        this.inGroup.Clear();
    }

    private bool HadNoNews(ulong contentId, TimeSpan now) =>
        this.noNews.TryGetValue(contentId, out var asked) && now - asked < NoNewsTime;

    private void GiveUpOn(ulong contentId)
    {
        this.open = null;
        if (this.retried.Add(contentId))
        {
            if (this.openIsUrgent)
                this.urgent.Add(contentId);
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

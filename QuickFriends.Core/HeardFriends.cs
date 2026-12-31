namespace QuickFriends.Core;

public sealed class HeardFriends
{
    private static readonly TimeSpan PausePerFriend = TimeSpan.FromMinutes(3);

    private readonly HashSet<ulong> waiting = [];
    private readonly Dictionary<ulong, TimeSpan> takenAt = [];

    public static bool IsNamedIn(ReadOnlySpan<byte> line, ReadOnlySpan<byte> name)
    {
        if (name.IsEmpty)
            return false;

        for (var start = line.IndexOf(name); start >= 0; start = line.IndexOf(name))
        {
            var rest = line[(start + name.Length)..];
            var startsInsideWord = start > 0 && char.IsAsciiLetter((char)line[start - 1]);
            var endsInsideWord = !rest.IsEmpty && char.IsAsciiLetter((char)rest[0]);
            if (!startsInsideWord && !endsInsideWord)
                return true;
            line = rest;
        }

        return false;
    }

    public void Add(ulong contentId) => this.waiting.Add(contentId);

    public IReadOnlyList<ulong> TakeDue(IReadOnlyCollection<FriendStatus> friends, IReadOnlySet<ulong> inGroups, bool isFresh, TimeSpan now)
    {
        // A single check changes nothing in the row of a friend on your own world, only loading the list does.
        var checkable = friends.Where(f => f.OtherWorld || !f.Known).Select(f => f.ContentId).ToHashSet();
        this.waiting.ExceptWith(inGroups);
        if (isFresh)
            this.waiting.IntersectWith(checkable);

        var due = this.waiting.Where(checkable.Contains).Where(id => !this.takenAt.TryGetValue(id, out var taken) || now - taken >= PausePerFriend).ToList();
        foreach (var id in due)
        {
            this.waiting.Remove(id);
            this.takenAt[id] = now;
        }

        return due;
    }

    public void PutBack(IEnumerable<ulong> notAsked)
    {
        foreach (var id in notAsked)
        {
            if (this.takenAt.Remove(id))
                this.waiting.Add(id);
        }
    }

    public void Clear()
    {
        this.waiting.Clear();
        this.takenAt.Clear();
    }
}

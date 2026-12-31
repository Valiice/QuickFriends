namespace QuickFriends.Core;

public enum PageAction
{
    Deliver,
    Hold,
    Drop,
    NotOurs,
}

public sealed class PageLoad
{
    private const int MaxFriends = 200;

    private readonly Dictionary<ushort, byte[]> held = [];
    private readonly byte requestId;
    private int requestedEnd;

    public PageLoad(PageHeader first, int expectedCount)
    {
        this.requestId = first.RequestId;
        this.Expected = first.NextIndex;
        this.Finished = first.IsLast;
        if (this.Finished)
            return;

        var extra = new List<ushort>();
        var end = Math.Min(expectedCount, MaxFriends);
        for (var index = first.NextIndex + PageHeader.FriendsPerPage; index < end; index += PageHeader.FriendsPerPage)
            extra.Add((ushort)index);
        this.Extra = extra;
        this.requestedEnd = first.NextIndex + ((extra.Count + 1) * PageHeader.FriendsPerPage);
    }

    public IReadOnlyList<ushort> Extra { get; } = [];

    public ushort Expected { get; private set; }

    public bool Finished { get; private set; }

    public bool IsFor(PageHeader page) => page.RequestId == this.requestId;

    public bool WasRequested(ushort startIndex) => startIndex < this.requestedEnd || this.held.ContainsKey(startIndex);

    public PageAction Accept(PageHeader page, ReadOnlySpan<byte> bytes)
    {
        if (!this.IsFor(page))
            return PageAction.NotOurs;
        if (this.Finished || page.StartIndex < this.Expected)
            return PageAction.Drop;
        if (page.StartIndex == this.Expected)
            return PageAction.Deliver;

        this.held[page.StartIndex] = bytes.ToArray();
        return PageAction.Hold;
    }

    public bool TryTakeHeld(out byte[] page)
    {
        page = [];
        if (this.Finished || !this.held.Remove(this.Expected, out var next))
            return false;

        page = next;
        return true;
    }

    public void Delivered(PageHeader page)
    {
        this.Expected = page.NextIndex;
        this.Finished = page.IsLast;
        if (this.Finished)
            this.held.Clear();
    }

    public void FallBack() => this.requestedEnd = 0;
}

using System.Runtime.InteropServices;
using CharacterData = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;

namespace QuickFriends;

internal sealed class ChangeCheck
{
    private const int IntervalMs = 250;

    private long next;
    private int stamp;
    private bool outdated = true;

    public void Reset() => this.outdated = true;

    public bool IsDue()
    {
        var now = Environment.TickCount64;
        if (!this.outdated && now < this.next)
            return false;
        this.next = now + IntervalMs;
        return true;
    }

    public bool HasChanged(ReadOnlySpan<CharacterData> people, int surroundings)
    {
        var hash = default(HashCode);
        hash.AddBytes(MemoryMarshal.AsBytes(people));
        hash.Add(surroundings);
        var now = hash.ToHashCode();
        if (now == this.stamp && !this.outdated)
            return false;
        this.stamp = now;
        this.outdated = false;
        return true;
    }
}

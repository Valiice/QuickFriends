namespace QuickFriends.Windows;

internal sealed class CachedText<TKey>(Func<TKey, string> build)
    where TKey : struct, IEquatable<TKey>
{
    private TKey? key;
    private string text = string.Empty;

    public string For(TKey now)
    {
        if (this.key is { } last && last.Equals(now))
            return this.text;
        this.key = now;
        return this.text = build(now);
    }
}

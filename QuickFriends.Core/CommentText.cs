namespace QuickFriends.Core;

public static class CommentText
{
    private const int MostLines = 4;

    public static string FromGame(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();

    public static string ToGame(string text) => text.TrimEnd().Replace('\n', '\r');

    public static int VisibleLines(string text) => Math.Min(text.AsSpan().Count('\n') + 1, MostLines);

    public static int BytesToKeep(ReadOnlySpan<byte> text, int maxCharacters)
    {
        var characters = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var startsCharacter = (text[i] & 0xC0) != 0x80;
            if (startsCharacter && ++characters > maxCharacters)
                return i;
        }

        return text.Length;
    }
}

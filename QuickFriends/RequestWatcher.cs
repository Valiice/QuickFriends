using Dalamud.Game.Chat;

namespace QuickFriends;

internal sealed class RequestWatcher : IDisposable
{
    // Requests sent, received, accepted, declined, canceled and expired.
    private static readonly uint[] RequestMessages = [10, 11, 78, 79, 82, 83, 7487, 7488, 7490];

    private readonly Action changed;

    public RequestWatcher(Action changed)
    {
        this.changed = changed;
        Services.ChatGui.LogMessage += this.OnMessage;
    }

    public void Dispose() => Services.ChatGui.LogMessage -= this.OnMessage;

    private void OnMessage(ILogMessage message)
    {
        if (!RequestMessages.Contains(message.LogMessageId))
            return;
        Diagnostics.Event($"friend request message {message.LogMessageId}");
        this.changed();
    }
}

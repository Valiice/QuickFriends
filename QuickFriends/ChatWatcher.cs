using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;

namespace QuickFriends;

internal sealed unsafe class ChatWatcher : IDisposable
{
    private readonly Configuration config;
    private readonly Action heardSomeone;

    public ChatWatcher(Configuration config, Action heardSomeone)
    {
        this.config = config;
        this.heardSomeone = heardSomeone;
        Services.ChatGui.ChatMessage += this.OnMessage;
    }

    public HeardFriends Heard { get; } = new();

    public void Dispose() => Services.ChatGui.ChatMessage -= this.OnMessage;

    private void OnMessage(IHandleableChatMessage message)
    {
        // Plugins print as Debug, or Echo if the player chose that in Dalamud. Other players cannot write in either.
        var isFromPlugin = message.LogKind is XivChatType.Debug or XivChatType.Echo;
        if ((!isFromPlugin && message.LogKind != XivChatType.TellIncoming) || !this.config.CheckUnknown)
            return;

        var line = isFromPlugin ? message.OriginalMessage : message.OriginalSender;
        var found = this.Remember(line.Data.Span);
        if (found == 0)
            return;
        Diagnostics.Event($"heard {found} friends in chat, from a plugin {isFromPlugin}");
        this.heardSomeone();
    }

    private int Remember(ReadOnlySpan<byte> line)
    {
        var found = 0;
        var list = InfoProxyFriendList.Instance();
        for (var i = 0; i < list->CharDataSpan.Length; i++)
        {
            var friend = &list->CharData[i];
            var name = friend->Name;
            var length = name.IndexOf((byte)0);
            if (!FriendStore.IsAccepted(*friend) || !HeardFriends.IsNamedIn(line, length < 0 ? name : name[..length]))
                continue;
            this.Heard.Add(friend->ContentId);
            found++;
        }

        return found;
    }
}

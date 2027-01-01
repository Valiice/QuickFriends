using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using QuickFriends.Core;

namespace QuickFriends;

internal sealed unsafe class ChatWatcher : IDisposable
{
    private readonly Configuration config;
    private readonly SeenFriends seen;
    private readonly Action heardSomeone;
    private readonly List<ulong> named = [];

    public ChatWatcher(Configuration config, SeenFriends seen, Action heardSomeone)
    {
        this.config = config;
        this.seen = seen;
        this.heardSomeone = heardSomeone;
        Services.ChatGui.ChatMessage += this.OnMessage;
    }

    public HeardFriends Heard { get; } = new();

    public void Dispose() => Services.ChatGui.ChatMessage -= this.OnMessage;

    private void OnMessage(IHandleableChatMessage message)
    {
        // Plugins print as Debug, or Echo if the player chose that in Dalamud. Other players cannot write in either.
        var isFromPlugin = message.LogKind is XivChatType.Debug or XivChatType.Echo;
        var isTell = message.LogKind == XivChatType.TellIncoming;
        var isLogin = message.LogKind == XivChatType.FreeCompanyLoginLogout;
        var mayCheck = (isFromPlugin || isTell) && this.config.LooksUpFriends;
        var isOnline = (isTell || isLogin) && this.config.ShowLastSeen;
        if (!mayCheck && !isOnline)
            return;

        var line = isTell ? message.OriginalSender : message.OriginalMessage;
        this.FindNamed(line.Data.Span);
        if (this.named.Count == 0)
            return;
        Diagnostics.Event($"{this.named.Count} friends named in chat, {message.LogKind}");
        if (isOnline)
            this.named.ForEach(this.seen.See);
        if (!mayCheck)
            return;
        this.named.ForEach(this.Heard.Add);
        this.heardSomeone();
    }

    private void FindNamed(ReadOnlySpan<byte> line)
    {
        this.named.Clear();
        var list = InfoProxyFriendList.Instance();
        for (var i = 0; i < list->CharDataSpan.Length; i++)
        {
            var friend = &list->CharData[i];
            var name = friend->Name;
            var length = name.IndexOf((byte)0);
            if (FriendStore.IsAccepted(*friend) && HeardFriends.IsNamedIn(line, length < 0 ? name : name[..length]))
                this.named.Add(friend->ContentId);
        }
    }
}

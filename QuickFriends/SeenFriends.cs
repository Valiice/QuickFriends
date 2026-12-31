using FFXIVClientStructs.FFXIV.Client.UI.Info;
using CharacterData = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData;

namespace QuickFriends;

public sealed unsafe class SeenFriends(Configuration config)
{
    private bool changed;

    public void See(ulong contentId)
    {
        if (!config.ShowLastSeen)
            return;
        config.SeenOnline[contentId] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        this.changed = true;
    }

    public void SeeIfOnline(in CharacterData friend)
    {
        if (friend.State.HasFlag(CharacterData.OnlineStatus.Online) && FriendStore.IsAccepted(friend))
            this.See(friend.ContentId);
    }

    // For friends on another world the game repeats what it was told before, which can be old.
    public void SeeLoadedList()
    {
        foreach (ref readonly var friend in InfoProxyFriendList.Instance()->CharDataSpan)
        {
            if (!friend.IsOtherServer)
                this.SeeIfOnline(friend);
        }
    }

    public void Save()
    {
        if (!this.changed)
            return;
        this.changed = false;
        config.Save();
    }
}

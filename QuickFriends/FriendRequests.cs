using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace QuickFriends;

internal static unsafe class FriendRequests
{
    // The function behind the game's own Accept and Decline buttons. It only acts on people in the friend list.
    private const string AnswerSignature = "48 89 5C 24 ?? 48 89 6C 24 ?? 48 89 74 24 ?? 57 48 83 EC ?? 48 8B F1 41 0F B6 E8 48 8B 0D ?? ?? ?? ?? 48 8B FA E8 ?? ?? ?? ?? 48 85 C0 74 ?? 48 85 FF";

    private static readonly nint AnswerAddress = GameVersion.IsTested && Services.SigScanner.TryScanText(AnswerSignature, out var address) ? address : 0;

    // The list keeps showing an answered request until it is loaded again.
    private static readonly Dictionary<ulong, byte> AnsweredIn = [];

    public static bool CanAnswer => AnswerAddress != 0;

    public static bool IsAnswered(ulong contentId) => AnsweredIn.TryGetValue(contentId, out var request) && request == PageLoader.CurrentRequest;

    public static void Answer(ulong contentId, bool accept)
    {
        // The game would also send an answer for someone who is already a friend.
        if (!CanAnswer || IsAnswered(contentId) || !IsStillOpen(contentId))
        {
            Diagnostics.Event("friend request not answered, it is gone or already answered");
            return;
        }

        var answer = (delegate* unmanaged<InfoProxyFriendList*, ulong, byte, byte>)AnswerAddress;
        var sent = answer(InfoProxyFriendList.Instance(), contentId, (byte)(accept ? 1 : 0)) != 0;
        if (sent)
            AnsweredIn[contentId] = PageLoader.CurrentRequest;
        Diagnostics.Event($"friend request answered, accept {accept}, sent {sent}");
    }

    private static bool IsStillOpen(ulong contentId)
    {
        var sender = InfoProxyFriendList.Instance()->GetEntryByContentId(contentId);
        return sender != null && FriendStore.IsRequest(*sender);
    }
}

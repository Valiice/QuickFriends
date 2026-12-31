using System.Runtime.InteropServices;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using StatusFlag = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.OnlineStatus;
using QuickFriends.Core;
using LanguageFlag = FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyCommonList.CharacterData.LanguageMask;

namespace QuickFriends;

internal sealed unsafe class OwnStatus
{
    public const int MaxCommentBytes = 192;
    public const int MaxCommentLength = 60;

    private readonly byte[] lastComment = new byte[MaxCommentBytes + 1];

    // The game sends status, languages and comment together, so none of them may go out before it knows all three.
    public static bool IsReady => Mask != 0 && !InfoModule.Instance()->IsInCrossWorldDuty();

    public static bool CanChangeProfile => !GameActions.IsInDuty;

    public static ulong Mask => (ulong)InfoProxyDetail.Instance()->UpdateData.OnlineStatusMask;

    public static byte Languages => (byte)InfoProxyDetail.Instance()->UpdateData.LanguageMask;

    public string Comment { get; private set; } = string.Empty;

    public static bool CanUse(int status) => status switch
    {
        OnlineStatuses.LookingForParty => PartyControl.Size() < 2,
        // IsMentor is true for either kind, but the full Mentor status needs both.
        OnlineStatuses.Mentor => Services.PlayerState is { IsBattleMentor: true, IsTradeMentor: true },
        OnlineStatuses.BattleMentor => Services.PlayerState.IsBattleMentor,
        OnlineStatuses.TradeMentor => Services.PlayerState.IsTradeMentor,
        _ => true,
    };

    public static void SetStatus(int status)
    {
        var own = InfoProxyDetail.Instance();
        Diagnostics.Event($"status {status}, was {Mask:X}");
        if (status == OnlineStatuses.LookingForParty)
        {
            own->SendOnlineStatusUpdate((uint)status);
            return;
        }

        // The game keeps the New Adventurer mark next to whatever status is chosen.
        var mark = InfoModule.Instance()->IsOnlineStatusSet(OnlineStatuses.NewAdventurer) ? 1ul << OnlineStatuses.NewAdventurer : 0;
        own->SetUpdateLookingForPartyClassJobIdMask(0);
        own->SetUpdateClassJobId(0);
        own->SetUpdateOnlineStatus((StatusFlag)((1ul << status) | mark));
        own->SendUpdateData();
    }

    public static void SetLanguages(byte languages)
    {
        Diagnostics.Event($"languages {languages}, were {Languages}");
        var own = InfoProxyDetail.Instance();
        own->SetUpdateLanguageMask((LanguageFlag)languages);
        own->SendUpdateData();
    }

    public static void SetComment(string comment)
    {
        Diagnostics.Event($"search comment of {comment.Length} characters");
        var own = InfoProxyDetail.Instance();
        own->SetUpdateSearchComment(CommentText.ToGame(comment));
        own->SendUpdateData();
    }

    public void ReadComment()
    {
        ReadOnlySpan<byte> now = InfoProxyDetail.Instance()->UpdateData.SearchComment;
        if (now.SequenceEqual(this.lastComment))
            return;
        now.CopyTo(this.lastComment);
        var end = now.IndexOf((byte)0);
        this.Comment = CommentText.FromGame(SeString.Parse(end < 0 ? now : now[..end]).TextValue);
    }
}

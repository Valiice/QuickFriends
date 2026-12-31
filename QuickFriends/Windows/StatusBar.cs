using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class StatusBar(OnlineStatuses statuses, OwnStatus own)
{
    private const float StatusWidth = 170;
    private const float ColumnGap = 20;

    private static readonly int[] Choices =
    [
        OnlineStatuses.Online, OnlineStatuses.Away, OnlineStatuses.Busy, OnlineStatuses.RolePlaying, OnlineStatuses.LookingToMeld,
        OnlineStatuses.LookingForParty, OnlineStatuses.Mentor, OnlineStatuses.BattleMentor, OnlineStatuses.TradeMentor,
    ];

    private readonly CachedText<int> counter = new(length => $"{length}/{OwnStatus.MaxCommentLength}");
    private string? draft;

    public void UndoEdits() => this.draft = null;

    public void Draw(float width)
    {
        using var panel = new Theme.Panel(Theme.Muted, Theme.Track, width);
        ImGui.BeginDisabled(!OwnStatus.IsReady);
        ImGui.BeginGroup();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Bright, "Your search info");
        this.DrawStatus();
        ImGui.BeginDisabled(!OwnStatus.CanChangeProfile);
        DrawLanguages();
        ImGui.EndDisabled();
        ImGui.EndGroup();

        ImGui.SameLine(0, ColumnGap * ImGuiHelpers.GlobalScale);
        ImGui.BeginDisabled(!OwnStatus.CanChangeProfile);
        ImGui.BeginGroup();
        var used = ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.X + ((StatusWidth + ColumnGap) * ImGuiHelpers.GlobalScale);
        this.DrawComment(Theme.PanelContentWidth(width) - used);
        ImGui.EndGroup();
        ImGui.EndDisabled();
        ImGui.EndDisabled();
        if (!OwnStatus.CanChangeProfile && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("The game does not take a new comment or languages inside a duty.");
    }

    // The game adds marks such as Party Member next to the chosen status.
    private static int Chosen(ulong mask)
    {
        foreach (var id in Choices)
        {
            if (id != OnlineStatuses.Online && (mask & (1ul << id)) != 0)
                return id;
        }

        return OnlineStatuses.Online;
    }

    private static void DrawLanguages()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, "Languages");
        ImGui.SameLine();
        if (LanguageToggles.Draw("own", OwnStatus.Languages, "Shown to other players") is { } languages && languages != 0)
            OwnStatus.SetLanguages(languages);
    }

    private void DrawStatus()
    {
        var chosen = Chosen(OwnStatus.Mask);
        var (name, icon) = statuses[chosen];
        Theme.GameIcon(icon);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(StatusWidth * ImGuiHelpers.GlobalScale);
        using var combo = ImRaii.Combo("##status", name, ImGuiComboFlags.HeightLargest);
        if (!combo)
            return;
        foreach (var id in Choices)
        {
            if (!OwnStatus.CanUse(id))
                continue;
            if (Theme.Option(statuses[id].Name, id == chosen, statuses[id].Icon))
                OwnStatus.SetStatus(id);
        }
    }

    private void DrawComment(float width)
    {
        own.ReadComment();
        var text = this.draft ?? own.Comment;
        this.DrawCommentHeader(width, text);

        var lines = (CommentText.VisibleLines(text) * ImGui.GetTextLineHeight()) + (ImGui.GetStyle().FramePadding.Y * 2);
        var twoRows = (ImGui.GetFrameHeight() * 2) + ImGui.GetStyle().ItemSpacing.Y;
        if (Theme.TextBox("##comment", "Click to write something about yourself.", ref text, OwnStatus.MaxCommentBytes, new Vector2(width, Math.Max(lines, twoRows)), ImGuiInputTextFlags.CallbackEdit, KeepWithinLimit))
            this.draft = text == own.Comment ? null : text;
    }

    private void DrawCommentHeader(float width, string text)
    {
        var left = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Bright, "Search comment");
        ImGui.SameLine();
        ImGui.TextColored(text.Length < OwnStatus.MaxCommentLength ? Theme.Muted : Theme.Amber, this.counter.For(text.Length));
        if (this.draft is null)
            return;

        ImGui.SameLine();
        ImGui.SetCursorPosX(left + width - Theme.ButtonWidth("Undo") - ImGui.GetStyle().ItemSpacing.X - Theme.ButtonWidth("Save"));
        var undo = ImGui.Button("Undo");
        ImGui.SameLine();
        if (Theme.PrimaryButton("Save"))
            OwnStatus.SetComment(this.draft);
        else if (!undo)
            return;
        this.draft = null;
    }

    private static unsafe int KeepWithinLimit(ref ImGuiInputTextCallbackData data)
    {
        var keep = CommentText.BytesToKeep(new ReadOnlySpan<byte>(data.Buf, data.BufTextLen), OwnStatus.MaxCommentLength);
        if (keep < data.BufTextLen)
            data.DeleteChars(keep, data.BufTextLen - keep);
        return 0;
    }
}

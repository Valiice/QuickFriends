using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class RequestPrompt(Action<PersonRow> openMenu)
{
    private const string PopupId = "request";

    private PersonRow? sender;

    public void Open(PersonRow row)
    {
        this.sender = row;
        ImGui.OpenPopup(PopupId);
    }

    public void Draw()
    {
        if (this.sender is null)
            return;
        using var popup = ImRaii.Popup(PopupId);
        if (popup)
            this.DrawChoices(this.sender);
        else
            this.sender = null;
    }

    private void DrawChoices(PersonRow sender)
    {
        var answered = FriendRequests.IsAnswered(sender.ContentId);
        Theme.PopupTitle(sender.Name, sender.HomeWorld);
        ImGui.TextColored(Theme.Amber, answered ? "You answered this request." : "Wants to be your friend.");
        ImGui.TextColored(Theme.Muted, answered ? "Reload the list if it stays here." : "Expires a week after it was sent.");

        var canAccept = (sender.Actions & PersonAction.Accept) != 0;
        var locked = !FriendStore.ListReady || GameActions.IsInCrossWorldDuty;
        var half = Theme.HalfPopupButton;
        using (ImRaii.Disabled(answered || locked))
        {
            using (ImRaii.Disabled(!canAccept))
            {
                if (Theme.PrimaryButton("Accept", half))
                    Answer(sender, accept: true);
            }

            if (!canAccept && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("The game does not know who this is yet, so you can only decline or wait.");
            ImGui.SameLine();
            if (Theme.DangerButton("Decline", half))
                Answer(sender, accept: false);
        }

        if (ImGui.Button("Lodestone", half))
            GameActions.OpenLodestone(sender);
        ImGui.SameLine();
        using (ImRaii.Disabled(locked))
        {
            if (ImGui.Button("Game menu", half))
            {
                ImGui.CloseCurrentPopup();
                openMenu(sender);
            }
        }
    }

    private static void Answer(PersonRow sender, bool accept)
    {
        FriendRequests.Answer(sender.ContentId, accept);
        ImGui.CloseCurrentPopup();
    }
}

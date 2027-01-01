using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface.Utility.Raii;

namespace QuickFriends.Windows;

internal sealed class SettingsPanel(Configuration config, FriendStore store, Hotkey hotkey, BackgroundCheck background, Action extraRequestsChanged)
{
    private const VirtualKey FirstKeyboardKey = VirtualKey.BACK;

    private readonly VirtualKey[] keys = [.. Services.KeyState.GetValidVirtualKeys()
        .Where(key => key >= FirstKeyboardKey && key is not (VirtualKey.SHIFT or VirtualKey.CONTROL or VirtualKey.MENU))];
    private bool picking;
    private string importResult = string.Empty;

    public void Draw(float width)
    {
        using var panel = new Theme.Panel(Theme.Muted, Theme.Track, width);
        ImGui.TextColored(Theme.Bright, "Friend list");
        this.Toggle("Send more requests than the game does", config.ExtraRequests, this.SetExtraRequests, "Loads the whole list at once and checks friends on other worlds for you.\nOff keeps to what the game itself does: one page at a time, its own check after you log in,\nand one friend when you click the refresh button on their row.\nThe list still loads again after a cross-world duty and when a friend request changes,\nand every 30 minutes unless you turn that off too.");
        using (ImRaii.PushIndent())
        using (ImRaii.Disabled(!config.ExtraRequests))
        {
            this.Toggle("Look up friends with an unknown status", config.CheckUnknown, value => config.CheckUnknown = value, "Starts by itself when you open the list, and asks the server about one friend every 3 seconds.\nThe first time after you log in, the game asks about ten friends every 10 seconds.\nA friend on another world who sends you a tell, or whom another plugin names in chat, is checked too.\nOff leaves it to the Check other worlds button.");
        }

        this.Toggle("Show when offline friends were last seen", config.ShowLastSeen, value => config.ShowLastSeen = value, "The last time QuickFriends itself saw them online. They may have been online since then.\nIt sees friends when the list loads, when it checks them, when they send you a tell,\nand when a friend in your Free Company logs in or out.");
        this.Toggle("Check friends every 30 minutes, also when closed", config.CheckInBackground, this.SetBackground, "Loads the list and checks other worlds in the background, so last seen times are more accurate.\nIt waits while you are in a duty or a cutscene. Checks also keep going when you close the window.\nWithout extra requests it only loads the list, which does not show who is online on other worlds.");
        this.Toggle("Show colors and notes in the game's friend list", config.ExtrasInGameList, value => config.ExtrasInGameList = value);
        this.DrawImport();

        Heading("Opening");
        this.Toggle("Open instead of the game's Social window", config.ReplaceGameList, value => config.ReplaceGameList = value, "Your usual Social and Friend List keys open QuickFriends. Off opens the game's own windows. /quickfriends still opens this window.");
        this.DrawHotkey();

        Heading("Window and support");
        this.Toggle("Show Support and Discord buttons", config.ShowHeaderLinks, value => config.ShowHeaderLinks = value);
        this.Toggle("Debug trace", config.DebugTrace, value => config.DebugTrace = Diagnostics.Enabled = value, "Records what the plugin sees and decides, for troubleshooting.", Diagnostics.TracePath);
    }

    private void SetExtraRequests(bool enabled)
    {
        config.ExtraRequests = enabled;
        extraRequestsChanged();
    }

    private void SetBackground(bool enabled)
    {
        config.CheckInBackground = enabled;
        background.Restart();
    }

    private static void Heading(string title)
    {
        ImGui.Spacing();
        ImGui.Spacing();
        ImGui.TextColored(Theme.Bright, title);
    }

    private void DrawImport()
    {
        if (ImGui.Button("Import colors from Simple Tweaks"))
            this.importResult = ColorImport.Run(config, store);
        if (this.importResult.Length > 0)
        {
            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Muted, this.importResult);
        }
    }

    private void Toggle(string label, bool value, Action<bool> set, string? hint = null, string? detail = null)
    {
        if (Theme.Checkbox(label, ref value))
        {
            set(value);
            config.Save();
        }

        if (hint is null || !ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            return;
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(hint);
        if (detail is not null)
            ImGui.TextUnformatted(detail);
        ImGui.EndTooltip();
    }

    private void DrawHotkey()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted("Friend list key");
        ImGui.SameLine();
        if (ImGui.Button(this.picking ? "Press a key, Escape for none###hotkey" : config.Hotkey == VirtualKey.NO_KEY ? "None###hotkey" : config.Hotkey.GetFancyName()))
            this.picking = !this.picking;
        if (!this.picking)
            return;

        foreach (var key in this.keys)
        {
            if (!Services.KeyState[key])
                continue;
            // Otherwise Escape would also close the window.
            Services.KeyState[key] = false;
            this.picking = false;
            config.Hotkey = key == VirtualKey.ESCAPE ? VirtualKey.NO_KEY : key;
            config.Save();
            hotkey.Set(config.Hotkey);
            return;
        }
    }
}

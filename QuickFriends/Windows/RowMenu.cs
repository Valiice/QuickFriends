using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace QuickFriends.Windows;

internal sealed class RowMenu(GameMenu menu)
{
    private const string PopupId = "row";

    private bool opening;
    private bool shown;

    public void Open(PersonList list, ulong contentId)
    {
        menu.Open(list, contentId);
        this.opening = menu.IsOpen;
    }

    public void Close() => menu.Close();

    public void Draw()
    {
        if (!menu.IsOpen && !this.shown)
            return;

        menu.Update();
        if (this.opening && menu.Items.Count > 0)
        {
            this.opening = false;
            ImGui.OpenPopup(PopupId);
        }

        using var popup = ImRaii.Popup(PopupId);
        this.shown = popup;
        if (!popup)
        {
            // Letting go may open the next menu, and closing this one first would play a second sound.
            if (!this.opening && !ImGui.IsMouseDown(ImGuiMouseButton.Right))
                menu.Close();
            this.opening &= menu.IsOpen;
            return;
        }

        this.DrawItems();
        if (!menu.IsOpen)
            ImGui.CloseCurrentPopup();
    }

    private void DrawItems()
    {
        for (var i = 0; i < menu.Items.Count; i++)
        {
            var item = menu.Items[i];
            using var id = new Theme.RowId(i);
            if (!Theme.MenuItem(item.Name, item.Enabled, item.OpensSubmenu))
                continue;
            menu.Choose(i);
            return;
        }
    }
}

using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using QuickFriends.Core;

namespace QuickFriends.Windows;

internal sealed class FriendEditor(Configuration config, FriendStore store)
{
    private const string PopupId = "friend";
    private const int MaxNoteLength = 500;
    private static readonly Vector2 NoteSize = new(280, 90);

    private PersonRow? friend;
    private string note = string.Empty;
    private Vector4? color;
    private bool changed;

    public bool IsOpen => this.friend is not null;

    public void Open(PersonRow row)
    {
        this.Save();
        this.friend = row;
        // The row can be older than the last save while the list reloads.
        this.note = config.Notes.GetValueOrDefault(row.ContentId, string.Empty);
        this.color = config.Colors.TryGetValue(row.ContentId, out var own) ? ImGui.ColorConvertU32ToFloat4(own) : null;
        ImGui.OpenPopup(PopupId);
    }

    public void Draw()
    {
        if (this.friend is null)
            return;
        using var popup = ImRaii.Popup(PopupId);
        if (popup)
            this.DrawFields(this.friend);
        else
            this.Save();
    }

    public void Save()
    {
        if (this.friend is { } row && this.changed)
        {
            if (string.IsNullOrWhiteSpace(this.note))
                config.Notes.Remove(row.ContentId);
            else
                config.Notes[row.ContentId] = this.note.Trim();
            if (this.color is { } own)
                config.Colors[row.ContentId] = ImGui.ColorConvertFloat4ToU32(own with { W = 1 });
            else
                config.Colors.Remove(row.ContentId);
            config.Save();
            store.NotesOrColorsChanged();
        }

        this.friend = null;
        this.changed = false;
    }

    private void DrawFields(PersonRow row)
    {
        ImGui.TextColored(Theme.Bright, row.Name);
        ImGui.SameLine();
        ImGui.TextColored(Theme.Muted, row.HomeWorld);

        this.changed |= Theme.TextBox("##note", "Click to write a note only you can see.", ref this.note, MaxNoteLength, NoteSize * ImGuiHelpers.GlobalScale);

        var picked = this.color ?? Theme.Bright;
        var rgb = new Vector3(picked.X, picked.Y, picked.Z);
        if (ImGui.ColorEdit3("Name color", ref rgb, ImGuiColorEditFlags.NoInputs))
        {
            this.color = new Vector4(rgb, 1);
            this.changed = true;
        }

        if (this.color is not null)
        {
            ImGui.SameLine();
            if (ImGui.Button("Reset"))
            {
                this.color = null;
                this.changed = true;
            }
        }

        if (ImGui.Button("Lodestone"))
            GameActions.OpenLodestone(row);
        ImGui.SameLine();
        if (ImGui.Button("Copy link"))
            ImGui.SetClipboardText(GameActions.LodestoneLink(row));
    }
}

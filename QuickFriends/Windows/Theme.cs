using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;

namespace QuickFriends.Windows;

internal static class Theme
{
    public const ImGuiWindowFlags CardFlags =
        ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar;

    public static readonly Vector4 Background = new(0.08f, 0.09f, 0.12f, 0.95f);
    public static readonly Vector4 Track = new(1f, 1f, 1f, 0.08f);
    public static readonly Vector4 Hover = new(1f, 1f, 1f, 0.16f);
    public static readonly Vector4 Pressed = new(1f, 1f, 1f, 0.24f);
    public static readonly Vector4 Bright = new(0.93f, 0.94f, 0.97f, 1f);
    public static readonly Vector4 Muted = new(0.56f, 0.59f, 0.66f, 1f);
    public static readonly Vector4 Amber = new(0.98f, 0.69f, 0.28f, 1f);
    public static readonly Vector4 Red = new(0.96f, 0.39f, 0.39f, 1f);
    public static readonly Vector4 Blue = new(0.48f, 0.68f, 0.98f, 1f);
    public static readonly Vector4 Violet = new(0.62f, 0.6f, 0.94f, 1f);
    public static readonly Vector4 Green = new(0.42f, 0.83f, 0.56f, 1f);

    public const float PopupWidth = 280;

    public const string DiscordLink = "https://discord.gg/bvsj3ZDWpF";
    public static readonly Vector4 Discord = new(0.345f, 0.396f, 0.949f, 1f);

    private const float Gap = 8;
    private const float RowGap = 4;
    private const float WindowRounding = 10;
    private const float PanelRounding = 8;
    private const float ControlRounding = 5;
    private const float ScrollbarSize = 10;
    private const float ScrollbarGap = 3;
    private const float AccentWidth = 3;
    private const float TabLineHeight = 2;
    private const int WindowStyles = 15;
    private const int WindowColors = 27;
    private static readonly Vector2 WindowPadding = new(14, 12);
    private static readonly Vector2 PanelPadding = new(12, 10);
    private static readonly Vector2 ControlPadding = new(8, 4);
    private static readonly Vector2 PillPadding = new(8, 2);
    private static readonly Vector2 CellPadding = new(4, 2);
    private static readonly Vector4 Line = new(1f, 1f, 1f, 0.12f);
    private static readonly Vector4 Popup = Background with { W = 0.98f };
    private static readonly Vector4 Stripe = new(1f, 1f, 1f, 0.03f);
    private static readonly Vector4 Selection = Amber with { W = 0.35f };
    private static readonly Vector4 OnFill = Amber with { W = 0.18f };
    private static readonly Vector4 PrimaryHovered = Amber with { W = 0.85f };
    private static readonly Vector4 PrimaryPressed = Amber with { W = 0.7f };

    private const string SupportLink = "https://ko-fi.com/valiice";
    private const string DiscordLogo = "discord.png";
    private static readonly Vector4 DiscordHovered = Discord with { W = 0.8f };
    private static readonly Vector4 DiscordActive = new(0.28f, 0.32f, 0.8f, 1f);
    private static readonly Vector4 Support = new(1.0f, 0.35f, 0.35f, 0.9f);
    private static readonly Vector4 SupportActive = new(1.0f, 0.25f, 0.25f, 1.0f);
    private static readonly Vector4 SupportHovered = new(1.0f, 0.35f, 0.35f, 0.75f);
    private static readonly string Cog = FontAwesomeIcon.Cog.ToIconString();
    private static readonly string Times = FontAwesomeIcon.Times.ToIconString();
    private static float supportWidth;
    private static float discordWidth;
    private static ISharedImmediateTexture? discordLogo;

    public static void PushWindow()
    {
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, WindowRounding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, WindowPadding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, PanelRounding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ControlRounding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, ControlPadding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Gap, RowGap) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemInnerSpacing, new Vector2(RowGap) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.IndentSpacing, ImGui.GetTextLineHeight() + (Gap * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, ScrollbarSize * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, ScrollbarSize * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, CellPadding * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, 0.5f));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Background);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Popup);
        ImGui.PushStyleColor(ImGuiCol.Border, Line);
        ImGui.PushStyleColor(ImGuiCol.Text, Bright);
        ImGui.PushStyleColor(ImGuiCol.CheckMark, Amber);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Track);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Hover);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Pressed);
        ImGui.PushStyleColor(ImGuiCol.Button, Track);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Hover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Pressed);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Hover);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, Pressed);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, Pressed);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, Muted);
        ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, Selection);
        ImGui.PushStyleColor(ImGuiCol.Header, Track);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, Hover);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, Pressed);
        ImGui.PushStyleColor(ImGuiCol.TableHeaderBg, Track);
        ImGui.PushStyleColor(ImGuiCol.TableBorderLight, Track);
        ImGui.PushStyleColor(ImGuiCol.TableRowBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.TableRowBgAlt, Stripe);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Track);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Hover);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Pressed);
    }

    public static void PopWindow()
    {
        ImGui.PopStyleColor(WindowColors);
        ImGui.PopStyleVar(WindowStyles);
    }

    public static bool Checkbox(string label, ref bool value)
    {
        ImGui.Dummy(new Vector2(0, ImGui.GetFrameHeight()));
        ImGui.SameLine(0, 0);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (ControlPadding.Y * ImGuiHelpers.GlobalScale));
        using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero);
        return ImGui.Checkbox(label, ref value);
    }

    public static ImRaii.TreeNodeDisposable Fold(string label)
    {
        using var style = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(Gap / 2 * ImGuiHelpers.GlobalScale, 0));
        return ImRaii.TreeNode(label, ImGuiTreeNodeFlags.NoTreePushOnOpen);
    }

    public static float FooterHeight => ImGui.GetFrameHeightWithSpacing() + ImGui.GetStyle().ItemSpacing.Y;

    public static float PanelRight(float width) => width - (PanelPadding.X * ImGuiHelpers.GlobalScale);

    public static float PanelContentWidth(float width) => width - (((PanelPadding.X * 2) + AccentWidth) * ImGuiHelpers.GlobalScale);

    public static bool Header(string title, ref bool open, string closeHint, bool showLinks, string? betaHint = null, bool settingsOpen = false)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Muted, title);
        if (betaHint is not null)
            DrawBeta(betaHint);

        var style = ImGui.GetStyle();
        var width = (ImGui.GetFrameHeight() * 2) + style.ItemSpacing.X;
        if (showLinks)
            width += supportWidth + discordWidth + (style.ItemSpacing.X * 2);

        ImGui.SameLine();
        // Right-aligning before the Support width is known would widen the auto-sized window for good.
        if (!showLinks || supportWidth > 0)
            ImGui.SetCursorPosX(Math.Max(ImGui.GetCursorPosX(), ImGui.GetWindowWidth() - style.WindowPadding.X - width));
        if (showLinks)
            DrawLinks();
        var settings = HeaderButton(Cog, settingsOpen ? "Back" : "Settings", settingsOpen);
        ImGui.SameLine();
        if (HeaderButton(Times, closeHint))
            open = false;
        return settings;
    }

    private static void DrawBeta(string hint)
    {
        ImGui.SameLine();
        Pill("BETA", Amber, hint, ImGui.GetFrameHeight());
        if (ImGui.IsItemHovered())
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (ImGui.IsItemClicked())
            Util.OpenLink(DiscordLink);
    }

    private static void DrawLinks()
    {
        if (ImGuiComponents.IconButtonWithText(FontAwesomeIcon.Coffee, "Support", Support, SupportActive, SupportHovered))
            Util.OpenLink(SupportLink);
        supportWidth = ImGui.GetItemRectSize().X;
        ImGui.SameLine();
        if (DiscordButton("Discord"))
            Util.OpenLink(DiscordLink);
        discordWidth = ImGui.GetItemRectSize().X;
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Join Vali's Plugins on Discord: help, ideas and release news.");
        ImGui.SameLine();
    }

    public static bool DiscordButton(string label)
    {
        var style = ImGui.GetStyle();
        var icon = ImGui.GetTextLineHeight();
        var size = new Vector2((style.FramePadding.X * 2) + icon + style.ItemInnerSpacing.X + ImGui.CalcTextSize(label).X, ImGui.GetFrameHeight());
        var min = ImGui.GetCursorScreenPos();
        bool clicked;
        using (ImRaii.PushId(label))
        using (ImRaii.PushColor(ImGuiCol.Button, Discord).Push(ImGuiCol.ButtonHovered, DiscordHovered).Push(ImGuiCol.ButtonActive, DiscordActive))
            clicked = ImGui.Button("##discord", size);

        discordLogo ??= Services.TextureProvider.GetFromManifestResource(typeof(Theme).Assembly, DiscordLogo);
        var draw = ImGui.GetWindowDrawList();
        var iconMin = min + style.FramePadding;
        draw.AddImage(discordLogo.GetWrapOrEmpty().Handle, iconMin, iconMin + new Vector2(icon));
        draw.AddText(iconMin + new Vector2(icon + style.ItemInnerSpacing.X, 0), ImGui.GetColorU32(Bright), label);
        return clicked;
    }

    public static bool HeaderButton(string icon, string hint, bool on = false)
    {
        bool clicked;
        var size = new Vector2(ImGui.GetFrameHeight());
        using (new IconStyle(on ? Amber : Muted))
            clicked = ImGui.Button(icon, size);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(hint);
        return clicked;
    }

    public static bool TextBox(string id, string hint, ref string text, int maxBytes, Vector2 size, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None, ImGui.ImGuiInputTextCallbackDelegate? callback = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var changed = ImGui.InputTextMultiline(id, ref text, maxBytes, size, flags, callback);
        if (text.Length == 0 && !ImGui.IsItemActive())
            ImGui.GetWindowDrawList().AddText(min + ImGui.GetStyle().FramePadding, ImGui.GetColorU32(Muted), hint);
        return changed;
    }

    public static bool Entered() =>
        ImGui.IsItemDeactivated() && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));

    public static bool Toggle(string label, bool on, float? width = null)
    {
        var clicked = TextButton(label, width ?? ButtonWidth(label), out var min, out var size);
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, min + size, ImGui.GetColorU32(on ? OnFill : ImGui.IsItemHovered() ? Hover : Track), ImGui.GetStyle().FrameRounding);
        draw.AddText(min + ((size - ImGui.CalcTextSize(label)) / 2), ImGui.GetColorU32(on ? Amber : Muted), label);
        return clicked;
    }

    public static bool Tab(string label, bool selected)
    {
        var clicked = TextButton(label, ButtonWidth(label), out var min, out var size);
        var draw = ImGui.GetWindowDrawList();
        draw.AddText(min + ((size - ImGui.CalcTextSize(label)) / 2), ImGui.GetColorU32(selected || ImGui.IsItemHovered() ? Bright : Muted), label);
        if (selected)
            draw.AddRectFilled(min + new Vector2(0, size.Y - (TabLineHeight * ImGuiHelpers.GlobalScale)), min + size, ImGui.GetColorU32(Amber));
        return clicked;
    }

    public static void TabLine()
    {
        var y = ImGui.GetItemRectMax().Y;
        var left = ImGui.GetCursorScreenPos().X;
        ImGui.GetWindowDrawList().AddLine(new Vector2(left, y), new Vector2(left + ImGui.GetContentRegionAvail().X, y), ImGui.GetColorU32(Line));
    }

    public static void PopupTitle(string title, string detail)
    {
        ImGui.TextColored(Bright, title);
        ImGui.SameLine();
        ImGui.TextColored(Muted, detail);
    }

    public static Vector2 HalfPopupButton => new(((PopupWidth * ImGuiHelpers.GlobalScale) - ImGui.GetStyle().ItemSpacing.X) / 2, 0);

    public static bool PrimaryButton(string label, Vector2 size = default)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, Amber);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, PrimaryHovered);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, PrimaryPressed);
        ImGui.PushStyleColor(ImGuiCol.Text, Background);
        var clicked = ImGui.Button(label, size);
        ImGui.PopStyleColor(4);
        return clicked;
    }

    public static bool DangerButton(string label, Vector2 size = default)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, Red);
        var clicked = ImGui.Button(label, size);
        ImGui.PopStyleColor();
        return clicked;
    }

    public static float ButtonWidth(string label) => ImGui.CalcTextSize(label).X + (ImGui.GetStyle().FramePadding.X * 2);

    public static void AlignRight(float width) =>
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, ImGui.GetContentRegionAvail().X - width));

    private static float IconTextWidth(string label) => ButtonWidth(label) + ImGui.GetTextLineHeight() + ImGui.GetStyle().ItemInnerSpacing.X;

    public static bool IconTextButton(string icon, string label, string hint)
    {
        var style = ImGui.GetStyle();
        var slot = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, new Vector2(IconTextWidth(label), ImGui.GetFrameHeight()));
        var hovered = ImGui.IsItemHovered();
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, ImGui.GetItemRectMax(), ImGui.GetColorU32(hovered ? Hover : Track), style.FrameRounding);
        var color = ImGui.GetColorU32(Bright);
        var start = min + style.FramePadding;
        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(start + ((new Vector2(slot) - ImGui.CalcTextSize(icon)) / 2), color, icon);
        ImGui.PopFont();
        draw.AddText(start + new Vector2(slot + style.ItemInnerSpacing.X, 0), color, label);
        if (hovered)
            ImGui.SetTooltip(hint);
        return clicked;
    }

    public static void GameIcon(uint icon)
    {
        if (icon != 0)
            ImGui.Image(Services.TextureProvider.GetFromGameIcon(new GameIconLookup(icon)).GetWrapOrEmpty().Handle, new Vector2(ImGui.GetFrameHeight()));
    }

    public static bool Option(string label, bool selected, uint icon = 0)
    {
        using var id = ImRaii.PushId(label);
        var start = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable("##option", selected, ImGuiSelectableFlags.None, new Vector2(0, ImGui.GetFrameHeight()));
        ImGui.SetCursorPos(start);
        GameIcon(icon);
        if (icon != 0)
            ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        return clicked;
    }

    public static bool MenuItem(string label, bool enabled, bool opensSubmenu)
    {
        var arrow = ImGui.GetTextLineHeight();
        if (opensSubmenu)
        {
            var start = ImGui.GetCursorPos();
            ImGui.Dummy(new Vector2(ImGui.CalcTextSize(label).X + arrow + (Gap * ImGuiHelpers.GlobalScale), 0));
            ImGui.SetCursorPos(start);
        }

        var clicked = ImGui.Selectable(label, false, ImGuiSelectableFlags.DontClosePopups | (enabled ? 0 : ImGuiSelectableFlags.Disabled), new Vector2(0, ImGui.GetFrameHeight()));
        if (!opensSubmenu)
            return clicked;

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var tip = new Vector2(max.X - (arrow / 4), (min.Y + max.Y) / 2);
        ImGui.GetWindowDrawList().AddTriangleFilled(tip - new Vector2(arrow / 4, arrow / 4), tip, tip - new Vector2(arrow / 4, -arrow / 4), ImGui.GetColorU32(Muted));
        return clicked;
    }

    private static bool TextButton(string label, float width, out Vector2 min, out Vector2 size)
    {
        size = new Vector2(width, ImGui.GetFrameHeight());
        min = ImGui.GetCursorScreenPos();
        return ImGui.InvisibleButton(label, size);
    }

    public static void AlignToPill() => ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (PillPadding.Y * ImGuiHelpers.GlobalScale));

    public static float PillWidth(string text) => ImGui.CalcTextSize(text).X + (PillPadding.X * 2 * ImGuiHelpers.GlobalScale);

    public static void Pill(string text, Vector4 color, string? hint = null, float? lineHeight = null)
    {
        var padding = PillPadding * ImGuiHelpers.GlobalScale;
        var size = ImGui.CalcTextSize(text) + (padding * 2);
        var line = lineHeight ?? size.Y;
        var min = ImGui.GetCursorScreenPos() + new Vector2(0, (line - size.Y) / 2);
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, min + size, ImGui.GetColorU32(color with { W = 0.18f }), size.Y / 2);
        draw.AddText(min + padding, ImGui.GetColorU32(color), text);
        ImGui.Dummy(size with { Y = line });
        if (hint is not null && ImGui.IsItemHovered())
            ImGui.SetTooltip(hint);
    }

    public static bool ResetOnRightClick<T>(ref T value, T defaultValue)
    {
        if (!ImGui.IsItemClicked(ImGuiMouseButton.Right))
            return false;
        value = defaultValue;
        return true;
    }

    public static void Bar(float fraction, Vector4 color, float? width = null)
    {
        var size = new Vector2(width ?? ImGui.GetContentRegionAvail().X, 4 * ImGuiHelpers.GlobalScale);
        var min = ImGui.GetCursorScreenPos();
        var draw = ImGui.GetWindowDrawList();
        draw.AddRectFilled(min, min + size, ImGui.GetColorU32(Track), size.Y / 2);
        draw.AddRectFilled(min, min + new Vector2(size.X * Math.Clamp(fraction, 0, 1), size.Y), ImGui.GetColorU32(color), size.Y / 2);
        ImGui.Dummy(size);
    }

    // ImRaii allocates on every push, which adds up in rows that are drawn every frame.
    public readonly ref struct RowId : IDisposable
    {
        public RowId(int id) => ImGui.PushID(id);

        public void Dispose() => ImGui.PopID();
    }

    private readonly ref struct IconStyle : IDisposable
    {
        public IconStyle(Vector4 color)
        {
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.PushStyleColor(ImGuiCol.Button, Vector4.Zero);
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(0, ControlPadding.Y * ImGuiHelpers.GlobalScale));
        }

        public void Dispose()
        {
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(2);
            ImGui.PopFont();
        }
    }

    public readonly struct ScrollMargin : IDisposable
    {
        public readonly float Width;

        public ScrollMargin(bool scrolls)
        {
            var min = ImGui.GetWindowPos();
            ImGui.PushClipRect(min, min + ImGui.GetWindowSize(), false);
            this.Width = ImGui.GetContentRegionAvail().X + (scrolls ? ScrollbarSize * ImGuiHelpers.GlobalScale : 0);
        }

        public void Dispose() => ImGui.PopClipRect();
    }

    public readonly struct ScrollArea : IDisposable
    {
        public readonly bool Visible;

        // The scrollbar sits in the window padding, so cards keep the same margin on both sides.
        public ScrollArea(string id, float height = 0)
        {
            var min = ImGui.GetWindowPos();
            ImGui.PushClipRect(min, min + ImGui.GetWindowSize(), false);
            var width = ImGui.GetContentRegionAvail().X + ((ScrollbarSize + ScrollbarGap) * ImGuiHelpers.GlobalScale);
            this.Visible = ImGui.BeginChild(id, new Vector2(width, height));
        }

        public void Dispose()
        {
            ImGui.EndChild();
            ImGui.PopClipRect();
        }
    }

    // The panel size is only known after its content, so the content goes on the top draw channel first.
    public readonly struct Panel : IDisposable
    {
        private readonly Vector2 min;
        private readonly float width;
        private readonly Vector4 accent;
        private readonly Vector4 fill;

        public Panel(Vector4 accent, Vector4 fill, float width)
        {
            this.min = ImGui.GetCursorScreenPos();
            this.width = width;
            this.accent = accent;
            this.fill = fill;
            var draw = ImGui.GetWindowDrawList();
            draw.ChannelsSplit(2);
            draw.ChannelsSetCurrent(1);
            ImGui.SetCursorScreenPos(this.min + ((PanelPadding + new Vector2(AccentWidth, 0)) * ImGuiHelpers.GlobalScale));
            ImGui.BeginGroup();
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + PanelContentWidth(width));
        }

        public void Dispose()
        {
            ImGui.PopTextWrapPos();
            ImGui.EndGroup();
            var scale = ImGuiHelpers.GlobalScale;
            var rounding = PanelRounding * scale;
            var max = new Vector2(this.min.X + this.width, ImGui.GetItemRectMax().Y + (PanelPadding.Y * scale));
            var draw = ImGui.GetWindowDrawList();
            draw.ChannelsSetCurrent(0);
            draw.AddRectFilled(this.min, max, ImGui.GetColorU32(this.fill), rounding);
            draw.AddRectFilled(this.min, new Vector2(this.min.X + (AccentWidth * scale), max.Y), ImGui.GetColorU32(this.accent), rounding, ImDrawFlags.RoundCornersLeft);
            draw.ChannelsMerge();
            ImGui.SetCursorScreenPos(new Vector2(this.min.X, max.Y));
            // Reserve the full width so an auto-sized window grows to fit the panel.
            ImGui.Dummy(new Vector2(this.width, (Gap - RowGap) * scale));
        }
    }
}

using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using QuickFriends.Core;

namespace QuickFriends.Windows;

public enum MainTab
{
    Friends,
    Party,
    Search,
}

internal sealed class MainWindow : Window
{
    private const ImGuiWindowFlags ResizableCard = Theme.CardFlags & ~ImGuiWindowFlags.AlwaysAutoResize;
    private static readonly WindowSizeConstraints Resizable = new() { MinimumSize = new Vector2(780, 380), MaximumSize = new Vector2(float.MaxValue) };

    private const string BetaHint = "QuickFriends is in beta and still needs testing.\nFound a problem? Tell us on Discord.\nClick to join.";
    private static readonly string Title = "QuickFriends".ToUpperInvariant();
    private static readonly string[] TabNames = Enum.GetNames<MainTab>();

    private readonly Configuration config;
    private readonly StatusBar statusBar;
    private readonly FriendsTab friends;
    private readonly PartyTab party;
    private readonly SearchTab search;
    private readonly SettingsPanel settings;
    private readonly RowMenu menu;
    private readonly Action closed;
    private MainTab tab;
    private bool restoreSize = true;
    private Box box;

    public MainWindow(Configuration config, StatusBar statusBar, FriendsTab friends, PartyTab party, SearchTab search, SettingsPanel settings, RowMenu menu, Action closed)
        : base("QuickFriends###QuickFriendsMain", ResizableCard)
    {
        this.config = config;
        this.statusBar = statusBar;
        this.friends = friends;
        this.party = party;
        this.search = search;
        this.settings = settings;
        this.menu = menu;
        this.closed = closed;
        // Blurring redraws the whole screen every frame, and hardly shows behind this almost solid window.
        this.AllowBackgroundBlur = false;
    }

    public MainTab Tab
    {
        get => this.tab;
        set
        {
            this.LeaveTab();
            this.tab = value;
            this.LoadTab();
        }
    }

    public Box? Box => this.IsOpen ? this.box : null;

    public bool ShowSettings { get; private set; }

    public bool IsMinimized { get; private set; }

    public override void OnOpen() => this.Tab = MainTab.Friends;

    public override void OnClose()
    {
        this.LeaveTab();
        this.statusBar.UndoEdits();
        this.closed();
    }

    public void SaveEdits() => this.friends.SaveEdits();

    public void ShowFriends()
    {
        if (this.IsMinimized)
            this.ToggleMinimized();
        if (this.ShowSettings)
            this.ToggleSettings();
        if (!this.IsOpen)
            this.IsOpen = true;
        else if (this.tab != MainTab.Friends)
            this.Tab = MainTab.Friends;
    }

    public void ToggleMinimized()
    {
        this.IsMinimized = !this.IsMinimized;
        this.restoreSize = true;
        this.LeaveTab();
    }

    public void ToggleSettings()
    {
        this.ShowSettings = this.IsMinimized || !this.ShowSettings;
        this.LeaveTab();
        if (this.IsMinimized)
            this.ToggleMinimized();
    }

    public override void PreDraw()
    {
        this.Flags = this.IsMinimized ? Theme.CardFlags : ResizableCard;
        this.SizeConstraints = this.IsMinimized ? null : Resizable;
        this.Size = this.restoreSize && !this.IsMinimized ? this.config.WindowSize : null;
        this.restoreSize = false;
        Theme.PushWindow();
    }

    public override void PostDraw() => Theme.PopWindow();

    public override void Draw()
    {
        var place = ImGui.GetWindowPos() - ImGui.GetMainViewport().Pos;
        var size = ImGui.GetWindowSize();
        this.box = new Box(place.X, place.Y, size.X, size.Y);
        var open = this.IsOpen;
        if (Theme.Header(Title, ref open, "Hide. /quickfriends brings it back.", this.config.ShowHeaderLinks, BetaHint, this.ShowSettings && !this.IsMinimized))
            this.ToggleSettings();
        this.IsOpen = open;
        if (HeaderDoubleClicked())
            this.ToggleMinimized();
        if (this.IsMinimized)
            return;

        this.RememberSize();
        ImGui.Spacing();

        var width = ImGui.GetContentRegionAvail().X;
        if (this.ShowSettings)
        {
            this.settings.Draw(width);
            return;
        }

        if (!this.config.DiscordNoticeDismissed)
            DiscordNotice.Draw(this.config, "We now have a Discord!", "Help, ideas and release news for all of Vali's plugins.", "Join", width, markNew: false);

        this.statusBar.Draw(width);
        this.DrawTabs();
        ImGui.Spacing();
        switch (this.tab)
        {
            case MainTab.Friends:
                this.friends.Draw();
                break;
            case MainTab.Party:
                this.party.Draw();
                break;
            case MainTab.Search:
                this.search.Draw();
                break;
        }

        this.menu.Draw();
    }

    private void LeaveTab()
    {
        this.SaveEdits();
        this.menu.Close();
        this.search.Leave();
    }

    private void LoadTab()
    {
        if (this.tab == MainTab.Friends)
            this.friends.Refresh();
        else if (this.tab == MainTab.Party)
            PartyControl.Refresh();
    }

    private void DrawTabs()
    {
        for (var i = 0; i < TabNames.Length; i++)
        {
            if (i > 0)
                ImGui.SameLine();
            if (Theme.Tab(TabNames[i], i == (int)this.tab) && i != (int)this.tab)
                this.Tab = (MainTab)i;
        }

        Theme.TabLine();
    }

    private static bool HeaderDoubleClicked() =>
        ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered() && !ImGui.IsAnyItemHovered()
        && ImGui.GetMousePos().Y < ImGui.GetCursorScreenPos().Y;

    private void RememberSize()
    {
        var size = ImGui.GetWindowSize() / ImGuiHelpers.GlobalScale;
        if (this.restoreSize || size == this.config.WindowSize || ImGui.IsMouseDown(ImGuiMouseButton.Left))
            return;
        this.config.WindowSize = size;
        this.config.Save();
    }
}

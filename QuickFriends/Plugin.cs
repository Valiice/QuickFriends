using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using QuickFriends.Core;
using QuickFriends.Windows;

namespace QuickFriends;

public sealed partial class Plugin : IDalamudPlugin
{
    private const string CommandName = "/quickfriends";
    private static readonly TimeSpan HandoverTime = TimeSpan.FromMilliseconds(500);

    private readonly WindowSystem windowSystem = new("QuickFriends");
    private readonly MainWindow mainWindow;
    private readonly ChangelogWindow changelogWindow;
    private readonly Configuration config;
    private readonly FriendStore store;
    private readonly MenuSource menuSource = new();
    private readonly GameMenu gameMenu;
    private readonly PartyStore party;
    private readonly PlayerSearch search;
    private readonly FriendsTab friends;
    private readonly Hotkey hotkey;
    private readonly DevBridge? devBridge;
    private readonly FriendListWatcher? gameList;
    private readonly NativeList? nativeList;
    private readonly ListReplacer? replacer;
    private readonly CoveredWindows? coveredWindows;
    private readonly SeenFriends seen;
    private readonly BackgroundCheck background;
    private readonly CancellationTokenSource unloading = new();
    private PageLoader? loader;
    private StatusChecker? checker;
    private ChatWatcher? chat;
    private RequestWatcher? requests;
    private byte? backgroundRequest;
    private bool disposed;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Services>();
        var config = this.config = Configuration.Load(pluginInterface);
        Diagnostics.Start(config.DebugTrace);
        var current = typeof(Plugin).Assembly.GetName().Version ?? new Version();
        var all = LoadChangelog();
        // Dev builds keep the csproj version, so notes for the next release would otherwise be hidden.
        var releases = pluginInterface.IsDev ? all : Changelog.Shipped(all, current);
        var seenUpTo = releases.Select(r => r.Version).Append(current).Max()!;
        this.changelogWindow = new ChangelogWindow(releases, config, () => MarkSeen(config, seenUpTo));
        var statuses = new OnlineStatuses();
        var rows = new RowBuilder(statuses);
        this.store = new FriendStore(config, rows, new NameHistory());
        this.seen = new SeenFriends(config);
        this.background = new BackgroundCheck(config, () => this.backgroundRequest = PageLoader.Refresh() ? PageLoader.CurrentRequest : null);
        this.party = new PartyStore(rows);
        this.search = new PlayerSearch(rows);
        this.hotkey = new Hotkey(config.Hotkey, this.OnFriendListKey);
        this.gameMenu = new GameMenu(this.menuSource);
        var menu = new RowMenu(this.gameMenu);
        this.friends = new FriendsTab(config, this.store, () => this.loader, () => this.checker, this.ShowGameList, menu);
        this.mainWindow = new MainWindow(
            config,
            new StatusBar(statuses, new OwnStatus()),
            this.friends,
            new PartyTab(this.party, menu),
            new SearchTab(this.search, () => new SearchChoices(statuses), menu),
            new SettingsPanel(config, this.store, this.hotkey, this.background, this.ExtraRequestsChanged),
            menu,
            this.StopChecksWhenUnseen);
        this.windowSystem.AddWindow(this.mainWindow);
        this.windowSystem.AddWindow(this.changelogWindow);

        var unseen = Changelog.Unseen(releases, config.LastSeenVersion, freshInstall: pluginInterface.Reason == PluginLoadReason.Installer);
        Diagnostics.Event($"changelog: last seen {config.LastSeenVersion ?? "none"}, running {current}, {releases.Count} releases, {unseen.Count} unseen");
        if (unseen.Count > 0)
            this.changelogWindow.Show(unseen);
        else
            MarkSeen(config, seenUpTo);

        // Dalamud never calls Dispose on a plugin whose ctor threw, so tear down ourselves.
        try
        {
            pluginInterface.UiBuilder.Draw += this.windowSystem.Draw;
            pluginInterface.UiBuilder.OpenMainUi += this.OpenMain;
            pluginInterface.UiBuilder.OpenConfigUi += this.OpenMain;
            Services.CommandManager.AddHandler(CommandName, new CommandInfo((_, _) => this.ToggleMain())
            {
                HelpMessage = "Open or close your friend list.",
            });
            Services.ClientState.Logout += this.OnLogout;
            this.gameList = new FriendListWatcher();
            this.gameList.Closed += this.StopChecksWhenUnseen;
            this.nativeList = new NativeList(config);
            this.replacer = new ListReplacer(config, this.OpenMain, this.ToggleMain, this.mainWindow.ShowFriends);
            this.coveredWindows = new CoveredWindows(() => this.mainWindow.Box);
            if (GameVersion.IsTested)
                Services.Framework.RunOnFrameworkThread(this.StartHooks);
            else
                Services.Log.Warning("QuickFriends was made for game version {Tested}, not {Current}. It waits for an update.", GameVersion.Tested, GameVersion.Current);
            this.devBridge = this.CreateDevBridge(menu, statuses, releases);
            Warmup.Start(this.unloading.Token);
        }
        catch
        {
            this.Teardown();
            throw;
        }
    }

    public void Dispose() => this.Teardown();

    private void StartHooks()
    {
        if (this.disposed)
            return;
        try
        {
            this.loader = new PageLoader(this.config);
            this.checker = new StatusChecker(this.config, this.seen);
            this.loader.Started += this.CheckInGroups;
            this.loader.Loaded += this.CheckUnknownSoon;
            this.loader.Loaded += this.background.Restart;
            Services.ClientState.Login += this.background.Restart;
            this.background.Restart();
            this.chat = new ChatWatcher(this.config, this.seen, () => this.CheckHeard(isFresh: false));
            this.requests = new RequestWatcher(this.friends.ReloadSoon);
        }
        catch (Exception e)
        {
            Diagnostics.Error(e, "starting the friend list hooks");
            this.StopHooks();
        }
    }

    private void StopHooks()
    {
        this.disposed = true;
        Services.ClientState.Login -= this.background.Restart;
        this.background.Dispose();
        this.gameMenu.Close();
        this.menuSource.Dispose();
        this.requests?.Dispose();
        this.chat?.Dispose();
        this.checker?.Dispose();
        this.checker = null;
        this.loader?.Dispose();
        this.loader = null;
        this.seen.Save();
    }

    private void Teardown()
    {
        this.unloading.Cancel();
        this.config.FinishSaving();
        this.devBridge?.Dispose();
        this.coveredWindows?.Dispose();
        this.replacer?.Dispose();
        this.nativeList?.Dispose();
        this.gameList?.Dispose();
        Services.ClientState.Logout -= this.OnLogout;
        this.hotkey.Dispose();
        this.mainWindow.SaveEdits();
        Services.Framework.RunOnFrameworkThread(this.StopHooks).Wait();
        Services.CommandManager.RemoveHandler(CommandName);
        Services.PluginInterface.UiBuilder.OpenConfigUi -= this.OpenMain;
        Services.PluginInterface.UiBuilder.OpenMainUi -= this.OpenMain;
        Services.PluginInterface.UiBuilder.Draw -= this.windowSystem.Draw;
        this.windowSystem.RemoveAllWindows();
    }

    private static IReadOnlyList<Release> LoadChangelog()
    {
        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream("CHANGELOG.md");
        if (stream is null)
            return [];
        using var reader = new StreamReader(stream);
        return Changelog.Parse(reader.ReadToEnd());
    }

    private static void MarkSeen(Configuration config, Version seen)
    {
        var version = seen.ToString();
        if (config.LastSeenVersion == version)
            return;
        config.LastSeenVersion = version;
        config.Save();
        Diagnostics.Event($"changelog seen up to {version}");
    }

    private void OnLogout(int type, int code)
    {
        this.mainWindow.IsOpen = false;
        this.store.Clear();
        this.party.Clear();
        this.search.Clear();
        this.chat?.Heard.Clear();
        this.seen.Save();
    }

    private void ShowGameList()
    {
        this.replacer?.ShowGameList();
        this.mainWindow.IsOpen = false;
    }

    private void CheckInGroups()
    {
        if (this.mainWindow.IsOpen && this.checker?.StartGroupCheck() == true)
            this.chat?.Heard.Clear();
    }

    // The game marks the list as ready only after the last page is handled.
    private void CheckUnknownSoon() => Services.Framework.RunOnTick(() =>
    {
        if (this.disposed)
            return;
        this.seen.SeeLoadedList();
        var isBackgroundLoad = this.backgroundRequest == PageLoader.CurrentRequest;
        this.backgroundRequest = null;
        if (isBackgroundLoad)
        {
            this.checker?.StartIfIdle();
            return;
        }

        if (!this.mainWindow.IsOpen)
            return;
        this.CheckHeard(isFresh: true);
        this.checker?.StartUnknown();
    });

    private void CheckHeard(bool isFresh)
    {
        if (this.mainWindow.IsOpen && this.chat is not null)
            this.checker?.AskHeard(this.chat.Heard, isFresh);
    }

    private void ExtraRequestsChanged()
    {
        if (!this.config.ExtraRequests)
            this.checker?.Stop();
    }

    // Switching to the game's list closes this window a moment before that list opens.
    private void StopChecksWhenUnseen() => Services.Framework.RunOnTick(this.StopChecksIfUnseen, HandoverTime);

    private void StopChecksIfUnseen()
    {
        if (this.disposed || this.mainWindow.IsOpen || this.gameList?.IsOpen == true || this.checker is not { } checker)
            return;
        this.seen.Save();
        if (this.config.CheckInBackground)
            return;
        this.chat?.Heard.PutBack(checker.Schedule.NotAskedYet);
        checker.Stop();
    }

    private void OnFriendListKey()
    {
        if (this.config.ReplaceGameList)
            this.ToggleMain();
        else
            ListReplacer.PressFriendList();
    }

    private void ToggleMain()
    {
        if (Services.PlayerState.IsLoaded)
            this.mainWindow.Toggle();
    }

    private void OpenMain()
    {
        this.mainWindow.IsOpen = Services.PlayerState.IsLoaded;
        Diagnostics.Event($"open asked, window open {this.mainWindow.IsOpen}");
    }
}

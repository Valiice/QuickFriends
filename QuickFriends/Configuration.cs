using System.Numerics;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin;
using QuickFriends.Core;

namespace QuickFriends;

public class Configuration : IPluginConfiguration
{
    private readonly BackgroundSaver<Configuration> saver = new(
        snapshot => Services.PluginInterface.SavePluginConfig(snapshot),
        e => Diagnostics.Error(e, "saving the settings"));

    public int Version { get; set; } = 1;

    public bool FastLoading { get; set; } = true;

    public bool CheckUnknown { get; set; } = true;

    public Dictionary<ulong, int> FriendCounts { get; set; } = [];

    public Dictionary<ulong, string> Notes { get; set; } = [];

    public Dictionary<ulong, uint> Colors { get; set; } = [];

    public FriendSort Sort { get; set; } = FriendSort.Name;

    public int Groups { get; set; } = FriendFilter.AllGroups;

    public bool OnlineFirst { get; set; } = true;

    public bool ReplaceGameList { get; set; } = true;

    public bool ExtrasInGameList { get; set; } = true;

    public VirtualKey Hotkey { get; set; } = VirtualKey.NO_KEY;

    public Vector2 WindowSize { get; set; } = new(860, 560);

    public bool DebugTrace { get; set; }

    public string? LastSeenVersion { get; set; }

    public bool DiscordNoticeDismissed { get; set; }

    public bool ShowHeaderLinks { get; set; } = true;

    public static Configuration Load(IDalamudPluginInterface pluginInterface) =>
        pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

    public void Save() => this.saver.Save(this.Snapshot());

    public void FinishSaving() => this.saver.Finish();

    private Configuration Snapshot()
    {
        var snapshot = (Configuration)this.MemberwiseClone();
        snapshot.FriendCounts = new(this.FriendCounts);
        snapshot.Notes = new(this.Notes);
        snapshot.Colors = new(this.Colors);
        return snapshot;
    }
}

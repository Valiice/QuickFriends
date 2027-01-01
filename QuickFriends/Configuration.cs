using System.Numerics;
using Dalamud.Configuration;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin;
using Newtonsoft.Json;
using QuickFriends.Core;

namespace QuickFriends;

public class Configuration : IPluginConfiguration
{
    // The format of SavePluginConfig, which can only serialize and write in one go.
    private static readonly JsonSerializerSettings Format = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        TypeNameHandling = TypeNameHandling.Objects,
    };

    private readonly BackgroundSaver saver = new(
        json => Services.FileStorage.WriteAllTextAsync(Services.PluginInterface.ConfigFile.FullName, json).GetAwaiter().GetResult(),
        e => Diagnostics.Error(e, "saving the settings"));

    public int Version { get; set; } = 1;

    // Saved under its old name, so players who turned it off keep it off.
    [JsonProperty("FastLoading")]
    public bool ExtraRequests { get; set; } = true;

    public bool CheckUnknown { get; set; } = true;

    public Dictionary<ulong, int> FriendCounts { get; set; } = [];

    public Dictionary<ulong, string> Notes { get; set; } = [];

    public Dictionary<ulong, uint> Colors { get; set; } = [];

    public FriendSort Sort { get; set; } = FriendSort.Name;

    public int Groups { get; set; } = FriendFilter.AllGroups;

    public bool OnlineFirst { get; set; } = true;

    public bool GroupsFirst { get; set; }

    public bool ShowLastSeen { get; set; } = true;

    public bool CheckInBackground { get; set; } = true;

    [JsonIgnore]
    public bool LooksUpFriends => this.ExtraRequests && this.CheckUnknown;

    public Dictionary<ulong, long> SeenOnline { get; set; } = [];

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

    public void Save() => this.saver.Save(JsonConvert.SerializeObject(this, Formatting.Indented, Format));

    public void FinishSaving() => this.saver.Finish();
}

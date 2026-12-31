using Dalamud.Plugin.Ipc;
using QuickFriends.Core;

namespace QuickFriends;

internal sealed class NameHistory
{
    private readonly ICallGateSubscriber<((string, uint), (string, uint)[])[]> playerTrack =
        Services.PluginInterface.GetIpcSubscriber<((string, uint), (string, uint)[])[]>("PlayerTrack.GetAllPlayerNameWorldHistories");
    private volatile Dictionary<(string Name, uint World), string> oldNames = [];
    private bool asked;

    public int Version => this.oldNames.GetHashCode();

    public string OldNames(string name, uint homeWorld) => this.oldNames.GetValueOrDefault((name, homeWorld), string.Empty);

    public void Load()
    {
        if (this.asked || !this.playerTrack.HasFunction)
            return;
        this.asked = true;
        // PlayerTrack reads its whole database for this.
        Task.Run(this.Read);
    }

    public void AskAgain() => this.asked = false;

    private void Read()
    {
        try
        {
            this.oldNames = NameChanges.OldNames(this.playerTrack.InvokeFunc());
            Diagnostics.Event($"PlayerTrack knows old names of {this.oldNames.Count} players");
        }
        catch (Exception e)
        {
            Diagnostics.Error(e, "reading old names from PlayerTrack");
        }
    }
}

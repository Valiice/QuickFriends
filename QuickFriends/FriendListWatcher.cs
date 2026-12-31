using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;

namespace QuickFriends;

public sealed class FriendListWatcher : IDisposable
{
    private const string AddonName = "FriendList";

    public FriendListWatcher()
    {
        Services.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, AddonName, this.OnSetup);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, AddonName, this.OnFinalize);
    }

    public event Action? Closed;

    public bool IsOpen { get; private set; }

    public void Dispose() => Services.AddonLifecycle.UnregisterListener(this.OnSetup, this.OnFinalize);

    private void OnSetup(AddonEvent type, AddonArgs args)
    {
        this.IsOpen = true;
        Diagnostics.Event("friend list opened");
    }

    private void OnFinalize(AddonEvent type, AddonArgs args)
    {
        this.IsOpen = false;
        Diagnostics.Event("friend list closed");
        this.Closed?.Invoke();
    }
}

using System.Numerics;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using QuickFriends.Core;

namespace QuickFriends;

// Game windows always draw below plugin windows, so one that opens behind ours cannot be seen or clicked.
internal sealed unsafe class CoveredWindows : IDisposable
{
    private static readonly string[] Windows =
    [
        "CharaCard", "SocialDetailA", "SocialDetailB", "FreeCompanyProfile", "FriendGroupEdit", "TeleportHousingFriend", "LookingForGroupDetail", "ConfigCharacter", "SelectYesno",
    ];

    private readonly Func<Box?> cover;
    private readonly CancellationTokenSource unloading = new();

    public CoveredWindows(Func<Box?> cover)
    {
        this.cover = cover;
        Services.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, Windows, this.OnShown);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, Windows, this.OnShown);
    }

    public void Dispose()
    {
        Services.AddonLifecycle.UnregisterListener(this.OnShown);
        this.unloading.Cancel();
        this.unloading.Dispose();
    }

    private void OnShown(AddonEvent type, AddonArgs args)
    {
        if (this.cover() is not null)
            this.UncoverNextTick(args.AddonName);
    }

    // The game puts a window in its place only after the events above.
    private void UncoverNextTick(string name) =>
        Services.Framework.RunOnTick(() => this.Uncover(name), delayTicks: 1, cancellationToken: this.unloading.Token);

    private void Uncover(string name)
    {
        var window = RaptureAtkUnitManager.Instance()->GetAddonByName(name);
        if (window == null || !window->IsVisible || this.cover() is not { } ours)
            return;

        var box = new Box(window->X, window->Y, window->GetScaledWidth(true), window->GetScaledHeight(true));
        var screen = AtkStage.Instance()->ScreenSize;
        if (Placement.Beside(ours, box, new Vector2(screen.Width, screen.Height)) is not { } place)
            return;
        window->SetPosition((short)place.X, (short)place.Y);
        Diagnostics.Event($"moved {name} from {box} to {place}, ours {ours}");
    }
}

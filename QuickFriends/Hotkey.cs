using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace QuickFriends;

public sealed unsafe class Hotkey : IDisposable
{
    private readonly Action pressed;
    private VirtualKey key = VirtualKey.NO_KEY;
    private bool wasDown;

    public Hotkey(VirtualKey key, Action pressed)
    {
        this.pressed = pressed;
        this.Set(key);
    }

    public static bool IsTyping => RaptureAtkModule.Instance()->IsTextInputActive() || ImGui.GetIO().WantTextInput;

    public void Set(VirtualKey next)
    {
        Services.Framework.Update -= this.OnUpdate;
        this.key = next;
        this.wasDown = true;
        if (next != VirtualKey.NO_KEY)
            Services.Framework.Update += this.OnUpdate;
    }

    public void Dispose() => Services.Framework.Update -= this.OnUpdate;

    private void OnUpdate(IFramework framework)
    {
        var down = Services.KeyState[this.key];
        if (down && !this.wasDown)
            this.Press();
        this.wasDown = down;
    }

    private void Press()
    {
        var typing = IsTyping;
        var modifier = HasModifier();
        Diagnostics.Event($"friend list key, typing {typing}, modifier {modifier}");
        if (typing || modifier)
            return;

        // Otherwise the game would act on the key too, for example O also opens Party Members.
        Services.KeyState[this.key] = false;
        this.pressed();
    }

    private static bool HasModifier() =>
        Services.KeyState[VirtualKey.SHIFT] || Services.KeyState[VirtualKey.CONTROL] || Services.KeyState[VirtualKey.MENU];
}

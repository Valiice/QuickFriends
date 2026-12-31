using System.Reflection;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Plugin.Services;

namespace QuickFriends;

// Plugins pick their menu entries by the window a menu belongs to. The game's list stays closed, so without this they see no window.
internal sealed class MenuSource : IDisposable
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private readonly IContextMenu? menus;
    private readonly FieldInfo? windowField;
    private string? window;

    public MenuSource()
    {
        try
        {
            var dalamud = typeof(IContextMenu).Assembly;
            var service = dalamud.GetType("Dalamud.Game.Gui.ContextMenu.ContextMenu", throwOnError: true)!;
            var menuArgs = dalamud.GetType("Dalamud.Game.Gui.ContextMenu.MenuArgs", throwOnError: true)!;
            var opened = service.GetField(nameof(IContextMenu.OnMenuOpened), Hidden) ?? throw new MissingFieldException(service.Name, nameof(IContextMenu.OnMenuOpened));
            this.windowField = menuArgs.GetField($"<{nameof(IMenuArgs.AddonName)}>k__BackingField", Hidden) ?? throw new MissingFieldException(menuArgs.Name, nameof(IMenuArgs.AddonName));
            this.menus = (IContextMenu)dalamud.GetType("Dalamud.Service`1", throwOnError: true)!.MakeGenericType(service).GetMethod("Get", Type.EmptyTypes)!.Invoke(null, null)!;
            // Goes in front of the other plugins, a normal subscription would come after them.
            opened.SetValue(this.menus, Delegate.Combine(new IContextMenu.OnMenuOpenedDelegate(this.OnOpened), (Delegate?)opened.GetValue(this.menus)));
        }
        catch (Exception e)
        {
            Services.Log.Warning(e, "Other plugins may add different entries to the right click menu than in the game's own list.");
        }
    }

    public void Dispose()
    {
        this.menus?.OnMenuOpened -= this.OnOpened;
    }

    public void OpenAs(PersonList list, Action open)
    {
        this.window = list switch
        {
            PersonList.Friends => "FriendList",
            PersonList.Party => "PartyMemberList",
            _ => "SocialList",
        };
        try
        {
            open();
        }
        finally
        {
            this.window = null;
        }
    }

    private void OnOpened(IMenuOpenedArgs args)
    {
        if (this.window is not null && args.AddonName is null)
            this.windowField!.SetValue(args, this.window);
    }
}

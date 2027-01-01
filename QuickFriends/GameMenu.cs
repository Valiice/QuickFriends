using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Text.SeStringHandling;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;
using QuickFriends.Core;

namespace QuickFriends;

public enum PersonList
{
    Friends,
    Party,
    Search,
}

public readonly record struct MenuItem(string Name, bool Enabled, bool OpensSubmenu);

// Game windows always draw below plugin windows, so the game's own menu stays off screen and ours shows its entries.
internal sealed unsafe class GameMenu(MenuSource source)
{
    private const string MainMenu = "ContextMenu";
    private const string Submenu = "AddonContextSub";
    private const int MainSubmenuMarks = 3;
    private const int SubmenuSubmenuMarks = 5;
    private const int RowClicked = 1;
    private const int OffScreen = -10_000;
    private const int OpenTimeoutMs = 1000;

    // Not named in ClientStructs: the list the search window works on, empty until that window was opened once.
    private const int SearchListOffset = 0x30;

    private static readonly string[] Menus = [MainMenu, Submenu];

    private readonly List<MenuItem> items = [];
    private ulong person;
    private long askedAt;
    private bool waiting;
    private bool listening;
    private string shown = MainMenu;

    public IReadOnlyList<MenuItem> Items => this.items;

    public bool IsOpen { get; private set; }

    public void Open(PersonList list, ulong contentId)
    {
        if (!GameVersion.IsTested)
            return;
        var index = IndexOf(list, contentId);
        Diagnostics.Event($"menu for {list} row {index}");
        if (index < 0)
            return;

        this.person = contentId;
        this.items.Clear();
        this.Wait(MainMenu);
        source.OpenAs(list, () => Click(list, index));
    }

    private static void Click(PersonList list, int index)
    {
        switch (list)
        {
            case PersonList.Friends:
                var friends = AgentFriendlist.Instance();
                if (friends->InfoProxy == null)
                    friends->InfoProxy = InfoProxyFriendList.Instance();
                AgentMessage.Send((AgentInterface*)friends, [RowClicked, index]);
                break;
            case PersonList.Party:
                PartyControl.OpenMenu(index);
                break;
            case PersonList.Search:
                var search = AgentModule.Instance()->GetAgentByInternalId(AgentId.Search);
                var found = (InfoProxySearch**)((byte*)search + SearchListOffset);
                if (*found == null)
                    *found = InfoProxySearch.Instance();
                AgentMessage.Send(search, [RowClicked, index]);
                break;
        }
    }

    public void Update()
    {
        if (!this.IsOpen)
            return;

        Hide(MainMenu);
        Hide(Submenu);
        if (this.items.Count > 0 && Find(this.shown) != null)
        {
            this.waiting = false;
            return;
        }

        if (this.waiting && Environment.TickCount64 - this.askedAt < OpenTimeoutMs)
            return;
        Diagnostics.Event(this.waiting ? "menu never opened" : "menu closed by the game");
        this.Close();
    }

    public void Choose(int index)
    {
        var menu = Find(this.shown);
        if (menu == null)
            return;

        Diagnostics.Event($"menu entry {index}");
        if (this.items[index].OpensSubmenu)
            this.Wait(Submenu);
        else
            this.Stop();
        menu->OnMenuSelected(index, 0);
    }

    public void Close()
    {
        if (!this.IsOpen)
            return;
        this.Stop();
        // The game leaves a submenu open when its parent goes.
        var submenu = Find(Submenu);
        if (submenu != null)
            submenu->Close(true);
        AgentContext.Instance()->Hide();
    }

    private static AddonContextMenu* Find(string name)
    {
        var addon = (AddonContextMenu*)RaptureAtkUnitManager.Instance()->GetAddonByName(name);
        if (addon == null || !addon->IsReady)
            return null;
        var isOpen = name == MainMenu ? AgentContext.Instance()->AddonId == addon->Id : addon->IsVisible;
        return isOpen ? addon : null;
    }

    private static void Hide(string name)
    {
        var menu = Find(name);
        if (menu == null)
            return;
        menu->SetPosition(OffScreen, OffScreen);
        // Gaolbreak closes a visible main menu on every click on a plugin window.
        if (name == MainMenu)
            menu->IsVisible = false;
    }

    private static int IndexOf(PersonList list, ulong contentId)
    {
        var people = list switch
        {
            PersonList.Friends => InfoProxyFriendList.Instance()->CharDataSpan,
            PersonList.Party => InfoProxyPartyMember.Instance()->CharDataSpan,
            _ => InfoProxySearch.Instance()->CharDataSpan,
        };
        for (var i = 0; i < people.Length; i++)
        {
            if (people[i].ContentId == contentId)
                return i;
        }

        return -1;
    }

    private void Wait(string menu)
    {
        this.IsOpen = true;
        this.waiting = true;
        this.shown = menu;
        this.askedAt = Environment.TickCount64;
        if (this.listening)
            return;
        this.listening = true;
        Services.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, Menus, this.OnShown);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, Menus, this.OnShown);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreFocusChanged, Menus, this.KeepOpen);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreHide, Submenu, this.KeepOpen);
    }

    private void Stop()
    {
        this.IsOpen = false;
        this.items.Clear();
        this.listening = false;
        Services.AddonLifecycle.UnregisterListener(this.OnShown, this.KeepOpen);
    }

    // A game menu closes when it loses focus, and Gaolbreak clears the focus on every click on a plugin window.
    private void KeepOpen(AddonEvent type, AddonArgs args)
    {
        if (!this.waiting && args is not AddonFocusChangedArgs { ShouldFocus: true })
            args.PreventOriginal();
    }

    // The window itself keeps values of longer menus it showed before, so only what it is opened with can be trusted.
    private void OnShown(AddonEvent type, AddonArgs args)
    {
        var values = args switch
        {
            AddonSetupArgs setup => new ReadOnlySpan<AtkValue>((void*)setup.AtkValues, (int)setup.AtkValueCount),
            AddonRefreshArgs refresh => new ReadOnlySpan<AtkValue>((void*)refresh.AtkValues, (int)refresh.AtkValueCount),
            _ => default,
        };
        var isSame = args.AddonName == this.shown && AgentContext.Instance()->TargetContentId == this.person;
        // Before the menu shows, or the game plays its hover sound for the entry under the mouse.
        ((AtkUnitBase*)args.Addon.Address)->SetPosition(OffScreen, OffScreen);
        if (isSame)
            this.Read(values, this.shown == Submenu ? SubmenuSubmenuMarks : MainSubmenuMarks);
        Diagnostics.Event($"menu {args.AddonName} {type} with {values.Length} values, {this.items.Count} entries, right person {isSame}");
    }

    private void Read(ReadOnlySpan<AtkValue> values, int submenuMarks)
    {
        this.items.Clear();
        if (values.Length <= submenuMarks)
            return;
        var shape = new MenuShape((int)values[0].UInt, values.Length, values[submenuMarks].UInt);
        for (var i = 0; i < shape.Items; i++)
        {
            var name = SeString.Parse(values[MenuShape.NameAt(i)].String.AsSpan()).TextValue;
            var off = shape.OffMarkAt(i) is { } mark && values[mark].Int != 0;
            this.items.Add(new MenuItem(name, !off, shape.OpensSubmenu(i)));
        }
    }
}

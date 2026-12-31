using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Client.Graphics;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace QuickFriends;

public sealed unsafe class NativeList : IDisposable
{
    private const string AddonName = "FriendList";
    private const uint NameNode = 10;
    private const uint NameNodeWithoutIcon = 8;
    private const int StringsPerFriend = 5;
    private const int TooltipString = 3;

    private readonly Configuration config;
    private readonly Dictionary<nint, (ByteColor Original, uint Painted)> repainted = [];

    public NativeList(Configuration config)
    {
        this.config = config;
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreDraw, AddonName, this.OnDraw);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreRequestedUpdate, AddonName, this.OnUpdate);
        Services.AddonLifecycle.RegisterListener(AddonEvent.PreFinalize, AddonName, this.OnClose);
    }

    private bool IsOn => this.config.ExtrasInGameList && GameVersion.IsTested;

    public void Dispose()
    {
        Services.AddonLifecycle.UnregisterListener(this.OnDraw, this.OnUpdate, this.OnClose);
        this.RestoreColors();
    }

    public static string[] Tooltips()
    {
        var strings = AtkStage.Instance()->GetStringArrayData(StringArrayType.FriendList);
        var tooltips = new string[InfoProxyFriendList.Instance()->CharDataSpan.Length];
        for (var i = 0; i < tooltips.Length; i++)
            tooltips[i] = strings->StringArray[(i * StringsPerFriend) + TooltipString].ToString();
        return tooltips;
    }

    private static AtkTextNode* VisibleName(AtkComponentListItemRenderer* row)
    {
        var name = row->GetTextNodeById(NameNode);
        if (name != null && name->IsVisible())
            return name;
        name = row->GetTextNodeById(NameNodeWithoutIcon);
        return name != null && name->IsVisible() ? name : null;
    }

    private void OnUpdate(AddonEvent type, AddonArgs args)
    {
        if (!this.IsOn || this.config.Notes.Count == 0)
            return;

        var strings = AtkStage.Instance()->GetStringArrayData(StringArrayType.FriendList);
        if (strings == null)
            return;
        var friends = InfoProxyFriendList.Instance()->CharDataSpan;
        for (var i = 0; i < friends.Length; i++)
        {
            if (this.config.Notes.TryGetValue(friends[i].ContentId, out var note))
                strings->SetValue((i * StringsPerFriend) + TooltipString, note, suppressUpdates: true);
        }
    }

    private void OnDraw(AddonEvent type, AddonArgs args)
    {
        if (!this.IsOn || this.config.Colors.Count == 0)
        {
            this.RestoreColors();
            return;
        }

        var list = ((AddonFriendList*)args.Addon.Address)->FriendList;
        if (list == null)
            return;
        var friends = InfoProxyFriendList.Instance()->CharDataSpan;
        for (var i = 0; i < list->AllocatedItemRendererListLength; i++)
        {
            var row = list->ItemRendererList[i].AtkComponentListItemRenderer;
            if (row == null || row->ListItemIndex < 0 || row->ListItemIndex >= friends.Length)
                continue;
            var name = VisibleName(row);
            if (name != null)
                this.Paint(name, friends[row->ListItemIndex].ContentId);
        }
    }

    private void Paint(AtkTextNode* name, ulong contentId)
    {
        // The game recolors a row when it reuses it for another friend, so our color may be gone already.
        var isOurs = this.repainted.TryGetValue((nint)name, out var paint) && name->TextColor.RGBA == paint.Painted;
        var original = isOurs ? paint.Original : name->TextColor;
        if (this.config.Colors.TryGetValue(contentId, out var color))
        {
            this.repainted[(nint)name] = (original, color);
            name->TextColor = new ByteColor { RGBA = color };
        }
        else if (this.repainted.Remove((nint)name))
        {
            name->TextColor = original;
        }
    }

    private void OnClose(AddonEvent type, AddonArgs args) => this.repainted.Clear();

    private void RestoreColors()
    {
        if (this.repainted.Count == 0)
            return;
        foreach (var (node, (original, _)) in this.repainted)
            ((AtkTextNode*)node)->TextColor = original;
        this.repainted.Clear();
    }
}

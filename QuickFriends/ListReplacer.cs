using Dalamud.Game.Agent;
using Dalamud.Game.Agent.AgentArgTypes;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using AgentId = Dalamud.Game.Agent.AgentId;
using GameAgentId = FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentId;

namespace QuickFriends;

public sealed unsafe class ListReplacer : IDisposable
{
    private const uint PartyMembersCommand = 12;
    private const uint FriendListCommand = 13;

    private readonly Configuration config;
    private readonly Action open;
    private readonly Action toggle;
    private readonly CancellationTokenSource unloading = new();
    private bool letThrough;

    public ListReplacer(Configuration config, Action open, Action toggle)
    {
        this.config = config;
        this.open = open;
        this.toggle = toggle;
        Services.AgentLifecycle.RegisterListener(AgentEvent.PreShow, AgentId.Friendlist, this.OnShow);
        Services.AgentLifecycle.RegisterListener(AgentEvent.PreShow, AgentId.PartyMember, this.OnShowParty);
    }

    public void Dispose()
    {
        Services.AgentLifecycle.UnregisterListener(this.OnShow);
        Services.AgentLifecycle.UnregisterListener(this.OnShowParty);
        this.unloading.Cancel();
        this.unloading.Dispose();
    }

    public void ShowGameList()
    {
        if (AgentFriendlist.Instance()->IsAgentActive())
            return;
        this.letThrough = true;
        PressFriendList();
        // The game can refuse the command, for example in a cutscene.
        Services.Framework.RunOnTick(() => this.letThrough = false, TimeSpan.FromSeconds(1), cancellationToken: this.unloading.Token);
    }

    // Showing the list agent directly would leave out the Social window around it.
    public static void PressFriendList() => UIModule.Instance()->ExecuteMainCommand(FriendListCommand);

    public static void PressPartyMembers() => UIModule.Instance()->ExecuteMainCommand(PartyMembersCommand);

    private static bool IsActive(GameAgentId id)
    {
        var agent = AgentModule.Instance()->GetAgentByInternalId(id);
        return agent != null && agent->IsAgentActive();
    }

    private void OnShow(AgentEvent type, AgentArgs args)
    {
        if (this.letThrough)
        {
            this.letThrough = false;
            return;
        }

        if (!this.config.ReplaceGameList)
            return;
        var fromTab = IsActive(GameAgentId.PartyMember) || IsActive(GameAgentId.Search);
        Diagnostics.Event($"in place of the game's friend list, from tab {fromTab}");
        this.ReplaceWith(args, fromTab ? this.open : this.toggle);
    }

    // The game's key for the Social window opens it on Party Members.
    private void OnShowParty(AgentEvent type, AgentArgs args)
    {
        var fromTab = IsActive(GameAgentId.Friendlist) || IsActive(GameAgentId.Search);
        if (!this.config.ReplaceGameList || !GameVersion.IsTested || fromTab)
            return;
        Diagnostics.Event("in place of the game's Social window");
        this.ReplaceWith(args, this.toggle);
    }

    private void ReplaceWith(AgentArgs args, Action show)
    {
        args.PreventOriginal();
        // The Social window may still be opening right now, so close it on the next tick.
        Services.Framework.RunOnTick(() => this.Replace(show), delayTicks: 1, cancellationToken: this.unloading.Token);
    }

    private void Replace(Action show)
    {
        if (IsActive(GameAgentId.Social))
            AgentModule.Instance()->GetAgentByInternalId(GameAgentId.Social)->Hide();
        show();
    }
}

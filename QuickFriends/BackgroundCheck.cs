using Dalamud.Game.ClientState.Conditions;

namespace QuickFriends;

internal sealed class BackgroundCheck(Configuration config, Action run) : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan BusyInterval = TimeSpan.FromMinutes(1);

    private CancellationTokenSource? waiting;

    private static bool IsBusy => !Services.PlayerState.IsLoaded || GameActions.IsInDuty || Services.Condition.Any(
        ConditionFlag.BetweenAreas, ConditionFlag.OccupiedInCutSceneEvent, ConditionFlag.WatchingCutscene, ConditionFlag.WatchingCutscene78);

    public void Restart()
    {
        this.Dispose();
        if (config.CheckInBackground)
            this.LookIn(Interval);
    }

    public void Look()
    {
        this.Dispose();
        if (IsBusy)
        {
            this.LookIn(BusyInterval);
            return;
        }

        this.LookIn(Interval);
        Diagnostics.Event("background check");
        run();
    }

    public void Dispose()
    {
        this.waiting?.Cancel();
        this.waiting?.Dispose();
        this.waiting = null;
    }

    private void LookIn(TimeSpan time)
    {
        this.waiting = new CancellationTokenSource();
        Services.Framework.RunOnTick(this.Look, time, cancellationToken: this.waiting.Token);
    }
}

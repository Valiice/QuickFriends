namespace QuickFriends.Core;

public sealed class BackgroundSaver<T>(Action<T> write, Action<Exception> failed)
    where T : class
{
    private readonly Lock gate = new();
    private T? newest;
    private Task writing = Task.CompletedTask;
    private bool finished;

    public void Save(T snapshot)
    {
        lock (this.gate)
        {
            this.newest = snapshot;
            this.writing = this.writing.ContinueWith(_ => this.WriteNewest(), TaskScheduler.Default);
            if (!this.finished)
                return;
        }

        this.Finish();
    }

    public void Finish()
    {
        Task last;
        lock (this.gate)
        {
            this.finished = true;
            last = this.writing;
        }

        last.Wait();
    }

    private void WriteNewest()
    {
        if (Interlocked.Exchange(ref this.newest, null) is not { } snapshot)
            return;
        try
        {
            write(snapshot);
        }
        catch (Exception e)
        {
            failed(e);
        }
    }
}

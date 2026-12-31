using System.Collections.Concurrent;
using QuickFriends.Core;
using Xunit;

namespace QuickFriends.Tests;

public sealed class BackgroundSaverTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly ManualResetEventSlim started = new();
    private readonly ManualResetEventSlim disk = new();
    private readonly ConcurrentQueue<string> written = [];
    private readonly ConcurrentQueue<Exception> errors = [];
    private readonly BackgroundSaver<string> saver;

    public BackgroundSaverTests() => this.saver = new BackgroundSaver<string>(this.Write, this.errors.Enqueue);

    public void Dispose() => this.disk.Set();

    [Fact]
    public void SavesDuringASlowWriteBecomeOneWriteOfTheLastState()
    {
        this.saver.Save("first");
        Assert.True(this.started.Wait(Patience));
        for (var i = 1; i <= 100; i++)
            this.saver.Save($"state {i}");
        Assert.Empty(this.written);

        this.disk.Set();
        this.saver.Finish();

        Assert.Equal(["first", "state 100"], this.written);
    }

    [Fact]
    public void TheLastStateIsWrittenLastHoweverSavesAndWritesOverlap()
    {
        this.disk.Set();
        for (var i = 0; i < 20_000; i++)
            this.saver.Save($"{i:00000}");
        this.saver.Finish();

        Assert.Equal(this.written.Order(StringComparer.Ordinal), this.written);
        Assert.Equal("19999", this.written.Last());
    }

    [Fact]
    public async Task FinishWaitsForTheRunningWriteAndTheOneBehindIt()
    {
        this.saver.Save("running");
        Assert.True(this.started.Wait(Patience));
        this.saver.Save("behind");
        var finish = Task.Factory.StartNew(this.saver.Finish, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await Task.Delay(100);
        Assert.False(finish.IsCompleted);

        this.disk.Set();

        await finish.WaitAsync(Patience);
        Assert.Equal(["running", "behind"], this.written);
    }

    [Fact]
    public async Task FinishingOnTheThreadThatSavedDoesNotDeadlock()
    {
        this.disk.Set();
        var framework = new OneThread();
        var unload = Task.Factory.StartNew(
            () =>
            {
                this.saver.Save("last click");
                this.saver.Finish();
            },
            CancellationToken.None,
            TaskCreationOptions.None,
            framework);

        await unload.WaitAsync(Patience);
        Assert.Equal(["last click"], this.written);
    }

    [Fact]
    public void ASaveAfterFinishIsWrittenBeforeItReturns()
    {
        this.disk.Set();
        this.saver.Finish();
        for (var i = 1; i <= 100; i++)
        {
            this.saver.Save($"late {i}");
            Assert.Equal(i, this.written.Count);
        }
    }

    [Fact]
    public void AFailedWriteIsOnlyReportedAndTheNextSaveStillWorks()
    {
        this.saver.Save("broken");
        Assert.True(this.started.Wait(Patience));
        this.saver.Save("fine");
        this.disk.Set();
        this.saver.Finish();
        this.saver.Save("broken");

        Assert.Equal(["fine"], this.written);
        Assert.Equal(["disk is full", "disk is full"], this.errors.Select(e => e.Message));
    }

    private void Write(string state)
    {
        this.started.Set();
        this.disk.Wait();
        if (state == "broken")
            throw new IOException("disk is full");
        this.written.Enqueue(state);
    }

    private sealed class OneThread : TaskScheduler
    {
        private readonly BlockingCollection<Task> tasks = [];

        public OneThread() => new Thread(this.Run) { IsBackground = true }.Start();

        protected override IEnumerable<Task> GetScheduledTasks() => this.tasks;

        protected override void QueueTask(Task task) => this.tasks.Add(task);

        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

        private void Run()
        {
            foreach (var task in this.tasks.GetConsumingEnumerable())
                this.TryExecuteTask(task);
        }
    }
}

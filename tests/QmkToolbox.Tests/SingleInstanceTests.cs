using QmkToolbox.Desktop.Services;
using Xunit;

namespace QmkToolbox.Tests;

/// <summary>Runs two claims on one per-test name inside a single process, as two app copies would.</summary>
public sealed class SingleInstanceTests : IDisposable
{
    private readonly string _name = $"qmk-toolbox-test-{Guid.NewGuid():N}";
    private readonly SingleInstance _first;

    public SingleInstanceTests()
    {
        _first = SingleInstance.TryAcquire(_name) ?? throw new InvalidOperationException("Name already claimed.");
    }

    public void Dispose() => _first.Dispose();

    [Fact]
    public void TryAcquire_WhileAnotherCopyHoldsTheName_IsRefused() =>
        Assert.Null(SingleInstance.TryAcquire(_name));

    [Fact]
    public async Task Forward_DeliversThePathToTheListeningCopyAsync()
    {
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        _first.Listen(received.SetResult);

        Assert.True(SingleInstance.Forward(_name, "/fw/second-launch.hex"));

        Assert.Equal("/fw/second-launch.hex", await received.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Forward_BeforeTheCopyListens_IsDeliveredOnceItDoesAsync()
    {
        Assert.True(SingleInstance.Forward(_name, "/fw/early-launch.hex"));

        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        _first.Listen(received.SetResult);

        Assert.Equal("/fw/early-launch.hex", await received.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Forward_FromSeveralCopiesAtOnce_DeliversEveryPathAsync()
    {
        string[] paths = [.. Enumerable.Range(0, 8).Select(i => $"/fw/burst-{i}.hex")];
        var received = new List<string>();
        var all = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _first.Listen(path =>
        {
            lock (received)
            {
                received.Add(path);
                if (received.Count == paths.Length)
                    all.SetResult();
            }
        });

        bool[] sent = await Task.WhenAll(paths.Select(p => Task.Run(() => SingleInstance.Forward(_name, p))));

        Assert.All(sent, Assert.True);
        await all.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(paths.Order(), received.Order());
    }

    [Fact]
    public void Forward_WhenNoCopyHoldsTheName_ReportsFailure() =>
        Assert.False(SingleInstance.Forward(_name + "-unclaimed", ""));
}

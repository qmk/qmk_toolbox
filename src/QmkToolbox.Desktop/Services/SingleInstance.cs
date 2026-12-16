using System.IO.Pipes;

namespace QmkToolbox.Desktop.Services;

/// <summary>
/// Limits the app to one running copy per user. The first copy holds a named mutex and listens
/// on a pipe; a later copy forwards its firmware path to the first and exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    public static readonly string DefaultName = $"qmk_toolbox_{Environment.UserName}";

    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
    }

    /// <summary>Claims <paramref name="name"/>, or returns null when another copy already holds it.</summary>
    public static SingleInstance? TryAcquire(string name)
    {
        var mutex = new Mutex(false, $@"Global\{name}", out bool createdNew);
        if (createdNew)
            return new SingleInstance(mutex, PipeName(name));
        mutex.Dispose();
        return null;
    }

    /// <summary>
    /// Sends <paramref name="path"/> (empty for a plain launch) to the copy holding
    /// <paramref name="name"/>. Returns false when that copy does not answer in time.
    /// </summary>
    public static bool Forward(string name, string path)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName(name), PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(TimeSpan.FromSeconds(2));
            using var writer = new StreamWriter(client);
            writer.Write(path);
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Calls <paramref name="onActivated"/> on a pool thread with each forwarded path.</summary>
    public void Listen(Action<string> onActivated)
    {
        // A copy that crashed leaves its socket file behind, and binding over it fails. Holding
        // the mutex proves no live copy owns the file.
        if (!OperatingSystem.IsWindows())
            File.Delete(_pipeName);

        _ = Task.Run(() => ListenAsync(onActivated, _stop.Token));
    }

    private async Task ListenAsync(Action<string> onActivated, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    _pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(stop);
                using var reader = new StreamReader(server);
                onActivated(await reader.ReadToEndAsync(stop));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException)
            {
                // A client that dropped mid-send costs only that one activation.
            }
        }
    }

    // On Unix a rooted pipe name is used verbatim as the socket path, which keeps the file
    // where Listen can remove a stale one.
    private static string PipeName(string name) =>
        OperatingSystem.IsWindows() ? name : Path.Combine(Path.GetTempPath(), name + ".sock");

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _mutex.Dispose();
    }
}

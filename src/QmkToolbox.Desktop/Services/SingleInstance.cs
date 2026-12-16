using System.IO.Pipes;
using System.Net.Sockets;
using System.Threading.Channels;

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
    private readonly Channel<string> _activations = Channel.CreateUnbounded<string>();

    private SingleInstance(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
    }

    /// <summary>
    /// Claims <paramref name="name"/> and starts accepting forwarded paths, or returns null when
    /// another copy already holds it or the claim cannot be made at all.
    /// </summary>
    public static SingleInstance? TryAcquire(string name)
    {
        try
        {
            // An unprefixed name is scoped to the terminal session on Unix, so copies started from
            // two terminals would not see each other.
            var mutex = new Mutex(false, $@"Global\{name}", out bool createdNew);
            if (!createdNew)
            {
                mutex.Dispose();
                return null;
            }

            var instance = new SingleInstance(mutex, PipeName(name));
            // A copy that crashed leaves its socket file behind, and binding over it fails.
            // Holding the mutex proves no live copy owns the file.
            if (!OperatingSystem.IsWindows())
                File.Delete(instance._pipeName);
            // Accepting starts here, before the UI exists, so a copy launched a moment later
            // finds a listener instead of timing out and opening a second window.
            _ = Task.Run(() => instance.AcceptAsync(instance._stop.Token));
            return instance;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException)
        {
            // The name or socket path belongs to another user. Running without the
            // single-instance guarantee beats not starting.
            return null;
        }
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
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException or SocketException)
        {
            return false;
        }
    }

    /// <summary>
    /// Calls <paramref name="onActivated"/> on a pool thread with each forwarded path, starting
    /// with any that arrived before this call.
    /// </summary>
    public void Listen(Action<string> onActivated) =>
        _ = Task.Run(async () =>
        {
            try
            {
                await foreach (string path in _activations.Reader.ReadAllAsync(_stop.Token))
                    onActivated(path);
            }
            catch (OperationCanceledException)
            {
            }
        });

    private async Task AcceptAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            NamedPipeServerStream server;
            try
            {
                server = new NamedPipeServerStream(
                    _pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SocketException)
            {
                // The endpoint is taken; retrying would spin. Later copies time out and open
                // their own window.
                return;
            }

            try
            {
                await using (server)
                {
                    await server.WaitForConnectionAsync(stop);
                    using var reader = new StreamReader(server);
                    _activations.Writer.TryWrite(await reader.ReadToEndAsync(stop));
                }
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

    // On Unix .NET uses a rooted pipe name verbatim as the socket path, so TryAcquire knows
    // which file to delete when a crashed copy leaves one behind.
    private static string PipeName(string name) =>
        OperatingSystem.IsWindows() ? name : Path.Combine(Path.GetTempPath(), name + ".sock");

    public void Dispose()
    {
        _stop.Cancel();
        _stop.Dispose();
        _mutex.Dispose();
    }
}

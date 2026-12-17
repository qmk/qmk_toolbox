using QmkToolbox.Core.Models;
using QmkToolbox.Core.Services;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

public abstract class BootloaderDevice(UsbDeviceInfo device, BootloaderServices services, bool resolvesComPort = false)
{
    public UsbDeviceInfo Device { get; } = device;
    protected BootloaderServices Services { get; } = services;

    public ushort VendorId => Device.VendorId;
    public ushort ProductId => Device.ProductId;
    public IReadOnlySet<string> Drivers => Device.Drivers;
    public string DevicePath => Device.DevicePath;

    public string PreferredDriver { get; init; } = "";
    public bool IsEepromFlashable { get; init; }
    public bool IsResettable { get; init; }
    public BootloaderType Type { get; init; }
    public string Name { get; init; } = "";

    /// <summary>
    /// The AVR part this device identified itself as, in the form the flash tools take
    /// (<c>atmega32u4</c>); null when it cannot tell.
    /// </summary>
    public string? DetectedMcu { get; protected set; }

    // The first port the resolver yields is the device's primary interface, the one a
    // bootloader is flashed through.
    protected Task<string?>? ComPortTask { get; } = resolvesComPort
        ? PollAsync(() => services.UsbResolver.EnumerateSerialPorts(device).FirstOrDefault(), services.PollDelayMs)
        : null;

#pragma warning disable VSTHRD002 // guarded by IsCompletedSuccessfully: Result on a completed task cannot block
    public override string ToString() =>
        ComPortTask is { IsCompletedSuccessfully: true }
            ? $"{Device} [{ComPortTask.Result ?? "port not found"}]"
            : Device.ToString()!;
#pragma warning restore VSTHRD002

    /// <summary>Completes once the device can be displayed, e.g. when its serial port appears.</summary>
    public virtual Task WhenReadyAsync() => ComPortTask ?? Task.CompletedTask;

    /// <param name="mcuOverride">The AVR part to flash as; null uses the detected chip.</param>
    public abstract Task FlashAsync(string? mcuOverride, string file);

    public virtual Task FlashEepromAsync(string? mcuOverride, string file) => Task.CompletedTask;

    public virtual Task ResetAsync(string? mcuOverride) => Task.CompletedTask;

    protected string RequireMcu(string? mcuOverride) =>
        mcuOverride ?? DetectedMcu ?? throw new McuNotDetectedException(
            $"{Name}: the chip could not be detected. Turn on Tools > Manual MCU Selection and choose it.");

    /// <summary>
    /// Cancelled when this device is removed while an operation is running against it. The
    /// orchestrator sets it for that operation's duration only; at any other time the device
    /// observes <see cref="CancellationToken.None"/>.
    /// </summary>
    internal CancellationToken OperationToken { get; set; }

    protected Task<int> RunToolAsync(string toolName, params string[] args) =>
        FlashService.RunToolAsync(toolName, args, Services.ToolProvider, Services.Output,
            Services.ProcessRunner, Services.TimeProvider, OperationToken);

    protected Task<int> RunToolAsync(string toolName, string[] args, MessageSink output) =>
        FlashService.RunToolAsync(toolName, args, Services.ToolProvider, output,
            Services.ProcessRunner, Services.TimeProvider, OperationToken);

    protected void Output(string message, MessageType type) => Services.Output(message, type);

    protected static void ValidateFileExtension(string file, params string[] extensions)
    {
        if (!extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            throw new UnsupportedFileFormatException(extensions);
    }

    // Serial ports, mass-storage volumes and HID interfaces appear some time after the USB
    // arrival event.
    protected static async Task<T?> PollAsync<T>(Func<T?> resolve, int delayMs)
        where T : class
    {
        const int attempts = 10;
        for (int i = 0; i < attempts; i++)
        {
            T? result = resolve();
            if (result != null)
                return result;
            if (i < attempts - 1)
                await Task.Delay(delayMs).ConfigureAwait(false);
        }
        return null;
    }

    protected Task<string?> FindMountPointAsync(string markerFile, bool markerRequired) =>
        PollAsync(() => Services.UsbResolver.FindMarkerVolume(Device, markerFile, markerRequired), Services.PollDelayMs);

    protected async Task<string> RequireComPortAsync()
    {
        string? comPort = ComPortTask is { } task ? await task.ConfigureAwait(false) : null;
        return comPort ?? throw new ComPortNotFoundException(Name);
    }
}

using QmkToolbox.Core.Models;
using QmkToolbox.Core.Services;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

public sealed record BootloaderServices(IFlashToolProvider ToolProvider, IUsbDeviceResolver UsbResolver, MessageSink Output)
{
    public IProcessRunner ProcessRunner { get; init; } = SystemProcessRunner.Shared;

    /// <summary>Clock for the flash-tool timeout.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>Delay between serial-port and mount-point resolution attempts.</summary>
    public int PollDelayMs { get; init; } = 250;

    /// <summary>Delay between marker-volume probes of an unrecognised mass-storage device.</summary>
    public int VolumeProbeDelayMs { get; init; } = 250;
}

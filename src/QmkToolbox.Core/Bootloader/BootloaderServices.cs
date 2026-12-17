using QmkToolbox.Core.Models;
using QmkToolbox.Core.Services;
using QmkToolbox.Usb.Discovery;
using QmkToolbox.Usb.Hid;

namespace QmkToolbox.Core.Bootloader;

public sealed record BootloaderServices(IFlashToolProvider ToolProvider, IUsbDeviceResolver UsbResolver, MessageSink Output)
{
    public IProcessRunner ProcessRunner { get; init; } = SystemProcessRunner.Shared;

    /// <summary>
    /// Enumerates the HID interfaces a device backs. They appear some time after the connect
    /// event, so retry on an empty result.
    /// </summary>
    public Func<UsbDeviceInfo, IEnumerable<HidInterfaceInfo>> HidInterfaces { get; init; } = _ => [];

    /// <summary>Clock for the flash-tool timeout.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>Delay between serial-port and mount-point resolution attempts.</summary>
    public int PollDelayMs { get; init; } = 250;

    /// <summary>Delay between marker-volume probes of an unrecognised mass-storage device.</summary>
    public int VolumeProbeDelayMs { get; init; } = 250;
}

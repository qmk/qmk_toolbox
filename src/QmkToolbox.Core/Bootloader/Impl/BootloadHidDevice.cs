using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class BootloadHidDevice : BootloaderDevice
{
    public BootloadHidDevice(UsbDeviceInfo device, BootloaderServices services)
        : base(device, services)
    {
        Type = BootloaderType.BootloadHid;
        Name = "BootloadHID";
        PreferredDriver = "HidUsb";
        IsResettable = true;
    }

    public override Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".hex");
        return RunToolAsync("bootloadHID", "-r", file);
    }

    public override Task ResetAsync(string? mcuOverride) =>
        RunToolAsync("bootloadHID", "-r");
}

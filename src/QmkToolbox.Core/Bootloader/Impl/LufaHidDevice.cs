using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class LufaHidDevice : BootloaderDevice
{
    public LufaHidDevice(UsbDeviceInfo device, BootloaderServices services, BootloaderType type)
        : base(device, services)
    {
        Type = type;
        Name = type == BootloaderType.QmkHid ? "QMK HID" : "LUFA HID";
        PreferredDriver = "HidUsb";
        DetectedMcu = "atmega32u4";
    }

    public override Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".hex");
        return RunToolAsync("hid_bootloader_cli", $"-mmcu={RequireMcu(mcuOverride)}", file, "-v");
    }
}

using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class PicotoolDevice : BootloaderDevice
{
    public PicotoolDevice(UsbDeviceInfo device, BootloaderServices services)
        : base(device, services)
    {
        string model = device.ProductId switch
        {
            0x0003 => "RP2040",
            0x000F => "RP2350",
            _ => $"0x{device.ProductId:X4}",
        };
        Type = BootloaderType.Picotool;
        Name = $"Picotool ({model})";
        PreferredDriver = "WinUSB";
        IsResettable = true;
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".uf2", ".bin");
        await RunToolAsync("picotool", "load", file).ConfigureAwait(false);
        await RunToolAsync("picotool", "reboot").ConfigureAwait(false);
    }

    public override Task ResetAsync(string? mcuOverride) =>
        RunToolAsync("picotool", "reboot");
}

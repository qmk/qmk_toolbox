using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class Wb32DfuDevice : BootloaderDevice
{
    public Wb32DfuDevice(UsbDeviceInfo device, BootloaderServices services)
        : base(device, services)
    {
        Type = BootloaderType.Wb32Dfu;
        Name = "WB32 DFU";
        PreferredDriver = "WinUSB";
        IsResettable = true;
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".bin", ".hex");

        if (string.Equals(Path.GetExtension(file), ".bin", StringComparison.OrdinalIgnoreCase))
            await RunToolAsync("wb32-dfu-updater_cli", "--toolbox-mode", "--dfuse-address", "0x08000000", "--download", file).ConfigureAwait(false);
        else
            await RunToolAsync("wb32-dfu-updater_cli", "--toolbox-mode", "--download", file).ConfigureAwait(false);
    }

    public override Task ResetAsync(string? mcuOverride) =>
        RunToolAsync("wb32-dfu-updater_cli", "--reset");
}

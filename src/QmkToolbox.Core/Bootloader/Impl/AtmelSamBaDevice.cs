using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class AtmelSamBaDevice : BootloaderDevice
{
    public AtmelSamBaDevice(UsbDeviceInfo device, BootloaderServices services)
        : base(device, services, resolvesComPort: true)
    {
        Type = BootloaderType.AtmelSamBa;
        Name = "Atmel SAM-BA";
        PreferredDriver = "usbser";
        IsResettable = true;
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".bin");
        string port = await RequireComPortAsync().ConfigureAwait(false);
        await RunToolAsync("mdloader", "-p", port, "-D", file, "--restart");
    }

    public override async Task ResetAsync(string? mcuOverride)
    {
        string port = await RequireComPortAsync().ConfigureAwait(false);
        await RunToolAsync("mdloader", "-p", port, "--restart");
    }
}

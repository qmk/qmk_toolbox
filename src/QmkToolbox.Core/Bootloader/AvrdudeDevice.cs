using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

internal abstract class AvrdudeDevice : BootloaderDevice
{
    private readonly string _programmer;

    protected AvrdudeDevice(
        UsbDeviceInfo device,
        BootloaderServices services,
        BootloaderType type,
        string name,
        string programmer,
        string preferredDriver,
        bool requiresComPort,
        bool isEepromFlashable)
        : base(device, services, requiresComPort)
    {
        Type = type;
        Name = name;
        PreferredDriver = preferredDriver;
        IsEepromFlashable = isEepromFlashable;
        _programmer = programmer;
    }

    private async Task RunAsync(string mcu, string target, string file)
    {
        // The whole -U value ("flash:w:/path/to/file:i") travels as one argument, so a path with
        // spaces needs no quoting.
        string[] port = ComPortTask == null ? [] : ["-P", await RequireComPortAsync().ConfigureAwait(false)];
        await RunToolAsync("avrdude", ["-p", mcu, "-c", _programmer, "-U", $"{target}:w:{file}:i", .. port]);
    }

    public override Task FlashAsync(string mcu, string file)
    {
        ValidateFileExtension(file, ".hex");
        return RunAsync(mcu, "flash", file);
    }

    public override Task FlashEepromAsync(string mcu, string file)
    {
        ValidateFileExtension(file, ".eep", ".hex");
        return RunAsync(mcu, "eeprom", file);
    }
}

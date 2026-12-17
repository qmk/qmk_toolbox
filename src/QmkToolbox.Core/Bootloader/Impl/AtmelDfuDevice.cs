using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class AtmelDfuDevice : BootloaderDevice
{
    // 2FF9 and 2FFB each cover two parts (646/647, 1286/1287) that dfu-programmer treats alike.
    private static readonly Dictionary<ushort, string> PartsByProductId = new()
    {
        [0x2FEF] = "atmega16u2",
        [0x2FF0] = "atmega32u2",
        [0x2FF3] = "atmega16u4",
        [0x2FF4] = "atmega32u4",
        [0x2FF9] = "at90usb646",
        [0x2FFA] = "at90usb162",
        [0x2FFB] = "at90usb1286",
    };

    public AtmelDfuDevice(UsbDeviceInfo device, BootloaderServices services, BootloaderType type)
        : base(device, services)
    {
        Type = type;
        Name = type == BootloaderType.QmkDfu ? "QMK DFU" : "Atmel DFU";
        PreferredDriver = "WinUSB";
        IsEepromFlashable = true;
        IsResettable = true;
        DetectedMcu = PartsByProductId.GetValueOrDefault(device.ProductId);
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".hex");
        string mcu = RequireMcu(mcuOverride);
        await RunToolAsync("dfu-programmer", mcu, "erase", "--force").ConfigureAwait(false);
        await Task.Delay(100).ConfigureAwait(false);
        await RunToolAsync("dfu-programmer", mcu, "flash", "--force", file).ConfigureAwait(false);
        await Task.Delay(100).ConfigureAwait(false);
        await RunToolAsync("dfu-programmer", mcu, "reset").ConfigureAwait(false);
    }

    public override async Task FlashEepromAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".eep", ".hex");
        string mcu = RequireMcu(mcuOverride);

        if (Type == BootloaderType.AtmelDfu)
            await RunToolAsync("dfu-programmer", mcu, "erase", "--force").ConfigureAwait(false);

        await RunToolAsync("dfu-programmer", mcu, "flash", "--force", "--suppress-validation", "--eeprom", file).ConfigureAwait(false);

        if (Type == BootloaderType.AtmelDfu)
            Output("Please reflash device with firmware now", MessageType.Bootloader);
    }

    public override Task ResetAsync(string? mcuOverride) =>
        RunToolAsync("dfu-programmer", RequireMcu(mcuOverride), "reset");
}

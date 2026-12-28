using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class HalfKayDevice : BootloaderDevice
{
    private const ushort BootloaderUsagePage = 0xFF9C;

    private static readonly Dictionary<ushort, string> PartsByUsage = new()
    {
        [0x1A] = "at90usb646",  // Teensy++ 1.0
        [0x1B] = "atmega32u4",  // Teensy 2.0
        [0x1C] = "at90usb1286", // Teensy++ 2.0
    };

    private readonly Task _detection;

    public HalfKayDevice(UsbDeviceInfo device, BootloaderServices services)
        : base(device, services)
    {
        Type = BootloaderType.HalfKay;
        Name = "HalfKay";
        PreferredDriver = "HidUsb";
        IsResettable = true;
        _detection = DetectAsync();
    }

    public override Task WhenReadyAsync() => _detection;

    // Must not fault: flash and reset await this task, and the orchestrator catches only
    // BootloaderException.
    private async Task DetectAsync()
    {
        try
        {
            DetectedMcu = await PollAsync(FindPart, Services.PollDelayMs).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Output($"HalfKay chip detection failed: {ex.Message}", MessageType.Debug);
        }
    }

    private string? FindPart() =>
        Services.HidInterfaces(Device)
            .Where(iface => iface.UsagePage == BootloaderUsagePage)
            .Select(iface => PartsByUsage.GetValueOrDefault(iface.Usage))
            .FirstOrDefault(part => part != null);

    private async Task<string> McuAsync(string? mcuOverride)
    {
        if (mcuOverride == null)
            await _detection.ConfigureAwait(false);
        return RequireMcu(mcuOverride);
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".hex");
        string mcu = await McuAsync(mcuOverride).ConfigureAwait(false);
        await RunToolAsync("teensy_loader_cli", $"-mmcu={mcu}", file, "-v").ConfigureAwait(false);
    }

    public override async Task ResetAsync(string? mcuOverride)
    {
        string mcu = await McuAsync(mcuOverride).ConfigureAwait(false);
        await RunToolAsync("teensy_loader_cli", $"-mmcu={mcu}", "-bv").ConfigureAwait(false);
    }
}

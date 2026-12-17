using System.Text;
using System.Text.RegularExpressions;
using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

internal abstract partial class AvrdudeDevice : BootloaderDevice
{
    private readonly string _programmer;

    protected AvrdudeDevice(
        UsbDeviceInfo device,
        BootloaderServices services,
        BootloaderType type,
        string name,
        string programmer,
        string? part,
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
        DetectedMcu = part;
    }

    private async Task RunAsync(string? mcuOverride, string target, string file)
    {
        // The whole -U value ("flash:w:/path/to/file:i") travels as one argument, so a path with
        // spaces needs no quoting.
        string[] port = ComPortTask == null ? [] : ["-P", await RequireComPortAsync().ConfigureAwait(false)];
        string mcu = mcuOverride ?? DetectedMcu ?? await ProbeTargetAsync(port).ConfigureAwait(false);
        await RunToolAsync("avrdude", ["-p", mcu, "-c", _programmer, "-U", $"{target}:w:{file}:i", .. port]);
    }

    [GeneratedRegex(@"Device signature = [0-9A-Fa-f ]+\(([^)]+)\)")]
    private static partial Regex ReportedParts();

    // The target behind a programmer can be swapped with no USB event, so every operation probes.
    private async Task<string> ProbeTargetAsync(string[] port)
    {
        var transcript = new StringBuilder();
        void collect(string text, MessageType type)
        {
            if (type is MessageType.CommandOutput or MessageType.CommandError)
            {
                // stdout and stderr are pumped concurrently.
                lock (transcript)
                    transcript.Append(text);
            }
            else
            {
                Output(text, type);
            }
        }

        // 1200 is the AT90S1200, which no keyboard uses, so avrdude always reports a mismatch. Before
        // comparing, it prints the signature it read and every part that has it, for example
        // "Device signature = 1E 95 02 (ATmega32, ATmega32A)".
        await RunToolAsync("avrdude", ["-p", "1200", "-c", _programmer, .. port], collect).ConfigureAwait(false);
        string text = transcript.ToString();
        Match reported = ReportedParts().Match(text);
        // The mismatch is expected, so the transcript is a tool error only when it names no part.
        if (text.Length > 0)
            Output(text, reported.Success ? MessageType.Debug : MessageType.CommandError);
        if (!reported.Success)
            throw new McuNotDetectedException($"{Name}: the target chip could not be read.");

        // Parts that share a signature program identically, so the first one stands for all.
        string part = reported.Groups[1].Value.Split(',')[0].Trim();
        Output($"Detected target: {part}", MessageType.Bootloader);
        return part;
    }

    public override Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".hex");
        return RunAsync(mcuOverride, "flash", file);
    }

    public override Task FlashEepromAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".eep", ".hex");
        return RunAsync(mcuOverride, "eeprom", file);
    }
}

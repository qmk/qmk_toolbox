using System.Globalization;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

internal sealed class DfuUtilDevice : BootloaderDevice
{
    private readonly DfuUtilBootloader _family;

    public DfuUtilDevice(DfuUtilBootloader family, UsbDeviceInfo device, BootloaderServices services)
        : base(device, services)
    {
        _family = family;
        Type = family.Type;
        Name = family.Name;
        PreferredDriver = "WinUSB";
        IsResettable = family.ResetSuffix != null;
    }

    private string DeviceId => $"{VendorId:X4}:{ProductId:X4}";

    public override Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, ".bin");

        string[] args = ["-a", _family.AltSetting.ToString(CultureInfo.InvariantCulture), "-d", DeviceId, .. _family.FlashSuffix ?? [], "-D", file];
        return RunToolAsync("dfu-util", args);
    }

    // The orchestrator calls this only when IsResettable; a null suffix would degrade to a
    // plain dfu-util invocation.
    public override Task ResetAsync(string? mcuOverride)
    {
        string[] args = ["-a", _family.AltSetting.ToString(CultureInfo.InvariantCulture), "-d", DeviceId, .. _family.ResetSuffix ?? []];
        return RunToolAsync("dfu-util", args);
    }
}

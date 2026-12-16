namespace QmkToolbox.Desktop.Services.Hid;

public interface IHidDevice
{
    ushort VendorId { get; }
    ushort ProductId { get; }
    /// <summary>Device revision in BCD format (e.g. <c>0x0200</c> = 2.00).</summary>
    ushort RevisionBcd { get; }
    /// <summary>HID usage page (top-level category, e.g. <c>0xFF31</c> for QMK console).</summary>
    ushort UsagePage { get; }
    ushort Usage { get; }
    string ManufacturerString { get; }
    string ProductString { get; }
    string DevicePath { get; }
    /// <summary><see langword="true"/> when the device exposes a QMK HID console interface.</summary>
    bool IsConsoleDevice { get; }
}

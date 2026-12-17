namespace QmkToolbox.Desktop.Services.Hid;

/// <summary>
/// Raises HID device hotplug and console-report events. Events fire on the listener's own
/// thread; subscribers marshal to the UI thread. Disposing stops listening and releases all
/// tracked devices.
/// </summary>
public interface IHidListener : IDisposable
{
    event Action<IHidDevice> HidDeviceConnected;

    event Action<IHidDevice> HidDeviceDisconnected;

    event Action<IHidDevice, string> ConsoleReportReceived;

    event Action<string> ErrorOccurred;

    void Start();
}

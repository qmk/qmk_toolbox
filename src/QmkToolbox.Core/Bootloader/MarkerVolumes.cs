using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

internal static class MarkerVolumes
{
    /// <summary>
    /// Returns the mount point of the volume <paramref name="device"/> backs that carries
    /// <paramref name="markerFile"/> at its root, or <see langword="null"/> when no such volume
    /// is mounted. When several volumes match, the first the resolver yields wins. When
    /// <paramref name="markerRequired"/> is false, a device with no marker volume yields the
    /// first volume it backs.
    /// </summary>
    public static string? FindMarkerVolume(
        this IUsbDeviceResolver resolver, UsbDeviceInfo device, string markerFile, bool markerRequired = true)
    {
        string[] mounts = [.. resolver.EnumerateVolumes(device)];
        string? mount = mounts.FirstOrDefault(m => File.Exists(Path.Combine(m, markerFile)))
            ?? (markerRequired ? null : mounts.FirstOrDefault());

        // Windows drive roots enumerate as "E:\". Without the trim, the separator reaches the
        // device's display name and breaks mount-point comparison.
        return mount?.TrimEnd('\\', '/');
    }
}

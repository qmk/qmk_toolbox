using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader;

/// <summary>
/// Recognises a mass-storage device that has no known VID/PID by the marker file on a volume it
/// mounts. Marker-probed bootloaders use per-board VID/PIDs, so the marker is the only general
/// way to identify them, and the volume appears only once the OS (or the user, on desktops that
/// don't automount) mounts the drive. The probe therefore runs for as long as the device stays
/// connected; <see cref="Cancel"/> ends it when the device is unplugged.
/// </summary>
internal sealed class MarkerVolumeProbe(BootloaderServices services)
{
    private readonly List<(UsbDeviceInfo Device, CancellationTokenSource Cancellation)> _probes = [];
    private readonly Lock _probesLock = new();

    /// <summary>
    /// Returns the bootloader device once <paramref name="device"/> mounts a volume carrying a
    /// probeable family's marker file, or <see langword="null"/> when it is not mass storage or
    /// the probe is cancelled. Completion can lag the arrival by however long the user takes to
    /// mount the drive.
    /// </summary>
    /// <param name="isMountClaimed">Reports mounts that already back a registered device. A marker
    /// volume can be claimed only once: when several unknown devices probe at once (a thumb drive
    /// alongside a keyboard), the second keeps waiting instead of claiming the first's.</param>
    public async Task<BootloaderDevice?> FindBootloaderAsync(UsbDeviceInfo device, Func<string, bool> isMountClaimed)
    {
        if (!device.IsMassStorage)
            return null;

        // Every stage of the arrival pipeline shares the [ORCH+] prefix in the Debug Log.
        services.Output($"[ORCH+] {device.TraceVidPidRev} -> mass storage, probing for" +
            $" {string.Join(", ", MassStorageBootloader.Probeable.Select(f => f.MarkerFile))} until removal",
            MessageType.Debug);

        var cancellation = new CancellationTokenSource();
        lock (_probesLock)
            _probes.Add((device, cancellation));
        try
        {
            while (true)
            {
                // The caller can be the UI thread, and the scan blocks for as long as the OS takes
                // to mount a slow volume.
                BootloaderDevice? found = await Task.Run(() => FindMounted(device, isMountClaimed), cancellation.Token)
                    .ConfigureAwait(false);
                if (found != null)
                {
                    // A removal during the scan has nothing registered to remove yet.
                    cancellation.Token.ThrowIfCancellationRequested();
                    return found;
                }
                await Task.Delay(services.VolumeProbeDelayMs, cancellation.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            services.Output(
                $"[ORCH+] {device.TraceVidPidRev} -> volume probe ended, device removed", MessageType.Debug);
            return null;
        }
        finally
        {
            lock (_probesLock)
                _probes.RemoveAll(p => p.Cancellation == cancellation);
            cancellation.Dispose();
        }
    }

    private BootloaderDevice? FindMounted(UsbDeviceInfo device, Func<string, bool> isMountClaimed)
    {
        foreach (MassStorageBootloader family in MassStorageBootloader.Probeable)
        {
            string? mount = services.UsbResolver.FindMarkerVolume(device, family.MarkerFile);
            if (mount == null || isMountClaimed(mount))
                continue;
            string? boardId = family.BoardIdReader?.Invoke(Path.Combine(mount, family.MarkerFile));
            services.Output(
                $"[ORCH+] {device.TraceVidPidRev} -> {family.Name} volume at \"{mount}\"" +
                (boardId == null ? "" : $" (Board-ID: {boardId})"), MessageType.Debug);
            return BootloaderFactory.CreateMassStorageDevice(family.Type, device, services, boardId, mount);
        }
        return null;
    }

    // The detector delivers a removal with the same UsbDeviceInfo instance it announced at
    // arrival (see IUsbEventsDetector.DeviceDisconnected), so matching uses reference identity,
    // not path or VID/PID.
    public void Cancel(UsbDeviceInfo device)
    {
        CancellationTokenSource? cancellation;
        lock (_probesLock)
            cancellation = _probes.FirstOrDefault(p => p.Device == device).Cancellation;
        cancellation?.Cancel();
    }
}

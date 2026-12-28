using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class MassStorageDevice : BootloaderDevice
{
    private readonly MassStorageBootloader _family;

    public string? MountPoint { get; private set; }

    public MassStorageDevice(MassStorageBootloader family, UsbDeviceInfo device, BootloaderServices services, string? boardId = null, string? mountPoint = null)
        : base(device, services)
    {
        _family = family;
        Type = family.Type;
        Name = boardId == null ? family.Name : $"{family.Name} ({boardId})";
        PreferredDriver = "USBSTOR";
        MountPoint = mountPoint;
    }

    public override async Task FlashAsync(string? mcuOverride, string file)
    {
        ValidateFileExtension(file, _family.Extensions);

        // Some LUFA MS boards mount a volume with no FLASH.BIN on it. Their VID/PID already
        // identifies them, so only a family recognised by its marker needs the marker here.
        MountPoint = await FindMountPointAsync(_family.MarkerFile, markerRequired: _family.ProbeOnUnknownDevice).ConfigureAwait(false);
        if (MountPoint == null)
        {
            Output("Mount point not found! The volume must be mounted before flashing.", MessageType.Error);
            return;
        }
        string destFile = Path.Combine(MountPoint, _family.DestFileName);

        // File.Delete/Copy block, and USB mass storage is slow enough to hang the UI thread.
        await Task.Run(() =>
        {
            try
            {
                // A volume is device-supplied content: a link there would redirect the write
                // to any file the user can reach.
                if (new FileInfo(destFile).LinkTarget != null)
                {
                    Output($"{destFile} is a link, refusing to write through it.", MessageType.Error);
                    return;
                }
                if (_family.DeleteBeforeCopy)
                {
                    Output($"Deleting {destFile}...", MessageType.Command);
                    File.Delete(destFile);
                }
                Output($"Copying {file} to {destFile}...", MessageType.Command);
                File.Copy(file, destFile, overwrite: true);
                Output(_family.CompletionMessage, MessageType.Bootloader);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Output($"IO ERROR: {e.Message}", MessageType.Error);
            }
        }).ConfigureAwait(false);
    }

    public override string ToString() =>
        MountPoint == null ? base.ToString() : $"{base.ToString()} [{MountPoint}]";
}

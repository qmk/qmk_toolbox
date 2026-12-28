using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class UsbAspDevice(UsbDeviceInfo device, BootloaderServices services)
    : AvrdudeDevice(device, services,
        BootloaderType.UsbAsp, "USBasp", programmer: "usbasp", part: null,
        preferredDriver: "libusbK", requiresComPort: false, isEepromFlashable: true);

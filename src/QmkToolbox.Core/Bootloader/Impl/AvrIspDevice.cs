using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class AvrIspDevice(UsbDeviceInfo device, BootloaderServices services)
    : AvrdudeDevice(device, services,
        BootloaderType.AvrIsp, "AVR ISP", programmer: "avrisp", part: null,
        preferredDriver: "usbser", requiresComPort: true, isEepromFlashable: false);

using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class UsbTinyIspDevice(UsbDeviceInfo device, BootloaderServices services)
    : AvrdudeDevice(device, services,
        BootloaderType.UsbTinyIsp, "USBtinyISP", programmer: "usbtiny", part: null,
        preferredDriver: "libusb0", requiresComPort: false, isEepromFlashable: true);

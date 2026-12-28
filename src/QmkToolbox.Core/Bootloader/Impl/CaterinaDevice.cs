using QmkToolbox.Core.Models;
using QmkToolbox.Usb.Discovery;

namespace QmkToolbox.Core.Bootloader.Impl;

internal sealed class CaterinaDevice(UsbDeviceInfo device, BootloaderServices services)
    : AvrdudeDevice(device, services,
        BootloaderType.Caterina, "Caterina", programmer: "avr109", part: "atmega32u4",
        preferredDriver: "usbser", requiresComPort: true, isEepromFlashable: true);

namespace QmkToolbox.Core.Bootloader;

public class ComPortNotFoundException(string deviceName)
    : BootloaderException($"{deviceName}: COM port not found.");

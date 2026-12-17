namespace QmkToolbox.Core.Bootloader;

public class ComPortNotFoundException(string deviceName)
    : IOException($"{deviceName}: COM port not found.");

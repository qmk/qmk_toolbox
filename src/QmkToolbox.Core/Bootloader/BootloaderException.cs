namespace QmkToolbox.Core.Bootloader;

/// <summary>
/// A failure of one device, with a message written for the user. Flash, reset and EEPROM
/// operations report it and continue with the next device.
/// </summary>
public abstract class BootloaderException(string message) : Exception(message);

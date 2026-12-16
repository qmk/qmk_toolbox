namespace QmkToolbox.Core.Bootloader;

public class UnsupportedFileFormatException(string[] supportedExtensions)
    : NotSupportedException($"Only firmware files in {string.Join("/", supportedExtensions)} format can be flashed with this bootloader!");

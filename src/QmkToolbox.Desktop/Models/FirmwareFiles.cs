namespace QmkToolbox.Desktop.Models;

public static class FirmwareFiles
{
    public static readonly string[] Extensions = [".hex", ".bin", ".uf2"];

    public static readonly string[] PickerPatterns = [.. Extensions.Select(e => "*" + e)];

    public static bool IsFirmwareFile(string path) =>
        Extensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase));
}

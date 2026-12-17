using Avalonia.Media;
using QmkToolbox.Core.Models;

namespace QmkToolbox.Desktop.Models;

/// <summary>
/// How the log renders one <see cref="MessageType"/>: stream discipline, leading prefix, and
/// per-theme colours.
/// </summary>
/// <param name="IsRawStream">
/// True for types that carry a raw byte stream (tool stdout/stderr, HID console output); the
/// log writes these verbatim so progress bars and partial lines render live. False for
/// discrete, line-oriented messages (status, errors, command echo).
/// </param>
/// <param name="Prefix">The leading marker rendered before a line (e.g. "&gt; ", "* ").</param>
public sealed record MessageTypeDescriptor(
    bool IsRawStream,
    string Prefix,
    Color DarkForeground,
    Color LightForeground,
    Color? DarkPrefixForeground = null,   // null = transparent (prefix still reserves its column)
    Color? LightPrefixForeground = null);

/// <summary>
/// Every <see cref="MessageType"/> value needs a row here; the exhaustiveness test fails
/// otherwise.
/// </summary>
public static class MessageTypeDescriptors
{
    // Each light colour is its dark counterpart's hue, darkened for contrast on a light background.
    private static readonly Color DarkText = Colors.White;
    private static readonly Color LightText = Color.Parse("#1A1A1A");
    private static readonly Color DarkMuted = Color.Parse("#C0C0C0");
    private static readonly Color LightMuted = Color.Parse("#222222");
    private static readonly Color DarkError = Color.Parse("#F08080");
    private static readonly Color LightError = Color.Parse("#B00020");
    private static readonly Color DarkHid = Color.Parse("#87CEEB");
    private static readonly Color LightHid = Color.Parse("#0066AA");

    public static readonly IReadOnlyDictionary<MessageType, MessageTypeDescriptor> All =
        new Dictionary<MessageType, MessageTypeDescriptor>
        {
            [MessageType.Bootloader] = new(false, "", Color.Parse("#FFFF00"), Color.Parse("#7A7000")),
            [MessageType.Command] = new(false, "> ", DarkText, LightText, DarkText, LightText),
            [MessageType.CommandError] = new(true, "> ", DarkMuted, LightMuted, DarkError, LightError),
            [MessageType.CommandOutput] = new(true, "> ", DarkMuted, LightMuted, DarkText, LightText),
            [MessageType.Debug] = new(false, "", Color.Parse("#7898B8"), Color.Parse("#486888")),
            [MessageType.Error] = new(false, "", DarkError, LightError),
            [MessageType.Hid] = new(false, "", DarkHid, LightHid),
            [MessageType.HidOutput] = new(true, "> ", Color.Parse("#F0FFFF"), Color.Parse("#006070"), DarkHid, LightHid),
            [MessageType.Info] = new(false, "* ", DarkMuted, LightMuted, DarkText, LightText),
            [MessageType.Usb] = new(false, "", DarkText, LightText),
            [MessageType.UdevOutput] = new(false, "", Color.Parse("#90EE90"), Color.Parse("#1A7A1A")),
        };

    public static MessageTypeDescriptor For(MessageType type) => All[type];
}


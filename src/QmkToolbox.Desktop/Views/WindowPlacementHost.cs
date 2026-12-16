using Avalonia;
using Avalonia.Controls;
using QmkToolbox.Desktop.Models;
using QmkToolbox.Desktop.Services;

namespace QmkToolbox.Desktop.Views;

internal static class WindowPlacementHost
{
    /// <summary>
    /// Restores <paramref name="window"/>'s last position and size when it opens and records
    /// them, keyed by its type name, when it closes. Each window saves settings as it closes,
    /// because auxiliary windows close after the main window has saved.
    /// </summary>
    public static void Track(Window window, SettingsService settings)
    {
        string key = window.GetType().Name;

        window.Opened += (_, _) =>
        {
            WindowBounds? saved = settings.Current.WindowBounds.TryGetValue(key, out WindowBounds b) ? b : null;
            (Size? size, PixelPoint? position) = WindowPlacement.Restore(saved, window.Screens.All.Select(s => s.WorkingArea));
            if (size is { } s)
            {
                window.Width = s.Width;
                window.Height = s.Height;
            }
            if (position is { } p)
                window.Position = p;
        };

        window.Closing += (_, e) =>
        {
            // A maximised or minimised window reports that state's bounds, not its normal ones.
            if (e.Cancel || window.WindowState != WindowState.Normal)
                return;
            settings.Current.WindowBounds[key] =
                new WindowBounds(window.Position.X, window.Position.Y, window.Width, window.Height);
            settings.Save();
        };
    }
}

using Avalonia;
using Optris.Icons.Avalonia;
using Optris.Icons.Avalonia.FontAwesome;
using QmkToolbox.Desktop.Services;

namespace QmkToolbox.Desktop;

/// <summary>Application entry point.</summary>
internal class Program
{
    /// <summary>This copy's claim on being the only one running; null under the XAML previewer.</summary>
    internal static SingleInstance? Instance { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        Instance = SingleInstance.TryAcquire(SingleInstance.DefaultName);
        // A copy that holds the claim but does not answer is still starting or already
        // exiting; a second window is better than a launch that does nothing.
        if (Instance is null && SingleInstance.Forward(SingleInstance.DefaultName, args.Length > 0 ? Path.GetFullPath(args[0]) : ""))
            return;

        IconProvider.Current.Register<FontAwesomeIconProvider>();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}

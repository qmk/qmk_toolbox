namespace QmkToolbox.Desktop.Services;

/// <summary>
/// Window-facing operations the main ViewModel triggers: file picking and the auxiliary
/// windows.
/// </summary>
public interface IWindowService
{
    Task<string?> PickFirmwareFileAsync();
    void ShowKeyTester();
    void ShowHidConsole();
    void ShowAbout();
    void ShowDebugLog();
}

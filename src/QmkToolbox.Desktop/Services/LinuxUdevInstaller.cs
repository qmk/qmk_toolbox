using QmkToolbox.Core.Models;
using QmkToolbox.Core.Services;

namespace QmkToolbox.Desktop.Services;

/// <summary>
/// Installs the bundled qmk_id helper and 50-qmk.rules into the system udev directories through
/// pkexec, then reloads the udev rules. Does nothing on other platforms.
/// </summary>
public static class LinuxUdevInstaller
{
    private const string QmkIdFilename = "qmk_id";
    private const string RulesFilename = "50-qmk.rules";

    public static async Task InstallAsync(
        IFlashToolProvider toolProvider, MessageSink output,
        IProcessRunner? processRunner = null)
    {
        if (!OperatingSystem.IsLinux())
            return;
        processRunner ??= SystemProcessRunner.Shared;

        string qmkIdSrc = toolProvider.GetDataFilePath(QmkIdFilename);
        string rulesSrc = toolProvider.GetDataFilePath(RulesFilename);

        if (!File.Exists(qmkIdSrc) || !File.Exists(rulesSrc))
        {
            output("udev resources not found. Please clear and re-extract resources via Tools → Clear Resources.", MessageType.Error);
            return;
        }

        string script = BuildInstallScript(qmkIdSrc, rulesSrc);

        // The temp directory is owner-only so no other local user can replace the
        // script between writing it and pkexec executing it.
        DirectoryInfo tmpDir = Directory.CreateTempSubdirectory("qmk_udev_");
        File.SetUnixFileMode(tmpDir.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        string scriptPath = Path.Combine(tmpDir.FullName, "install.sh");
        try
        {
            await File.WriteAllTextAsync(scriptPath, script).ConfigureAwait(false);
            File.SetUnixFileMode(scriptPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);

            try
            {
                using IRunningProcess process = processRunner.Start("pkexec", tmpDir.FullName, ["/bin/sh", scriptPath]);

                Task stdoutTask = ReadLinesAsync(process.StandardOutput, line => output(line, MessageType.UdevOutput));
                Task stderrTask = ReadLinesAsync(process.StandardError, line => output(line, MessageType.Error));

                await Task.WhenAll(stdoutTask, stderrTask);
                await process.WaitForExitAsync(CancellationToken.None);

                if (process.ExitCode != 0)
                    output($"udev installation failed with exit code {process.ExitCode}.", MessageType.Error);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                output("Could not start pkexec.", MessageType.Error);
            }
            catch (Exception ex)
            {
                output($"udev installation failed: {ex.Message}", MessageType.Error);
            }
        }
        finally
        {
            try
            {
                tmpDir.Delete(recursive: true);
            }
            catch { }
        }
    }

    /// <summary>
    /// Builds the privileged install script run under <c>pkexec /bin/sh</c>.
    /// </summary>
    internal static string BuildInstallScript(string qmkIdSrc, string rulesSrc)
    {
        // Paths are single-quoted because '$', '`' or '"' in a path would break double-quoted
        // embedding. Each ' in a path becomes '\'' (end quote, literal quote, reopen).
        static string shellSingleQuote(string p) => "'" + p.Replace("'", "'\\''") + "'";

        return $"""
            #!/bin/sh
            # Remove existing QMK udev rules and helpers from all standard locations
            for dir in /etc/udev/rules.d /run/udev/rules.d /usr/lib/udev/rules.d /usr/local/lib/udev/rules.d /lib/udev/rules.d; do
                for f in "$dir"/*-qmk.rules; do
                    [ -e "$f" ] && echo "Removing existing $f" && rm -f "$f"
                done
            done
            for dir in /usr/lib/udev /usr/local/lib/udev /lib/udev; do
                [ -e "$dir/qmk_id" ] && echo "Removing existing $dir/qmk_id" && rm -f "$dir/qmk_id"
            done

            echo "Installing /usr/lib/udev/qmk_id..." &&
            install -m 0755 {shellSingleQuote(qmkIdSrc)} /usr/lib/udev/qmk_id &&
            echo "Installing /etc/udev/rules.d/50-qmk.rules..." &&
            install -m 0644 {shellSingleQuote(rulesSrc)} /etc/udev/rules.d/50-qmk.rules &&
            echo "Reloading udev rules..." &&
            udevadm control --reload-rules &&
            udevadm trigger &&
            echo "Done."
            """;
    }

    private static async Task ReadLinesAsync(StreamReader reader, Action<string> onLine)
    {
        string? line;
        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            onLine(line);
    }
}

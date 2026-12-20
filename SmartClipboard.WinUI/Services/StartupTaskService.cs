using System.Diagnostics;

namespace SmartClipboard.WinUI.Services;

/// <summary>
/// Manages the "Run at Windows startup" registration via Windows Task Scheduler
/// (<c>schtasks.exe</c>): a per-user logon trigger running with highest privileges,
/// which bypasses the UAC prompt that an elevated <c>HKCU\...\Run</c> entry would hit.
/// </summary>
public sealed class StartupTaskService
{
    public const string TaskName = "SmartClipboard";

    /// <summary>Queries whether the scheduled logon task currently exists.</summary>
    public bool IsEnabled(out string? error)
    {
        var (exitCode, _, stderr) = RunSchtasks($"/Query /TN {TaskName}");
        error = exitCode == 0 || exitCode == 1 ? null : stderr;
        return exitCode == 0;
    }

    /// <summary>
    /// Creates (enable) or deletes (disable) the logon task. Returns <c>false</c> with an
    /// explanatory error when group policy or permissions block the operation, so the
    /// Settings UI can revert the toggle.
    /// </summary>
    public bool TrySetEnabled(bool enabled, out string? error)
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath))
        {
            error = "Could not determine the SmartClipboard executable path.";
            return false;
        }

        var arguments = enabled
            ? $"/Create /TN {TaskName} /TR \"\\\"{executablePath}\\\"\" /SC ONLOGON /RL HIGHEST /F"
            : $"/Delete /TN {TaskName} /F";

        var (exitCode, _, stderr) = RunSchtasks(arguments);
        if (exitCode != 0)
        {
            error = string.IsNullOrWhiteSpace(stderr)
                ? $"Task Scheduler rejected the change (exit code {exitCode})."
                : stderr.Trim();
            return false;
        }

        error = null;
        return true;
    }

    private static (int ExitCode, string StdOut, string StdErr) RunSchtasks(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "schtasks.exe",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return (-1, string.Empty, "Failed to start schtasks.exe.");
            }

            var stdout = process.StandardOutput.ReadToEnd();
            var stderr = process.StandardError.ReadToEnd();
            process.WaitForExit(15_000);
            return (process.HasExited ? process.ExitCode : -1, stdout, stderr);
        }
        catch (Exception ex)
        {
            return (-1, string.Empty, ex.Message);
        }
    }
}

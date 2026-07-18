using System.ComponentModel;
using System.Diagnostics;

namespace AutoFlow.App.Security;

internal static class ElevationService
{
    private const int OperationCancelled = 1223;

    public static bool RestartCurrentProcessElevated()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new InvalidOperationException("The current executable path is unavailable.");
        }

        var startInfo = CreateStartInfo(executablePath, Environment.GetCommandLineArgs().Skip(1));
        try
        {
            return Process.Start(startInfo) is not null;
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == OperationCancelled)
        {
            return false;
        }
    }

    internal static ProcessStartInfo CreateStartInfo(
        string executablePath,
        IEnumerable<string> arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        ArgumentNullException.ThrowIfNull(arguments);

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            UseShellExecute = true,
            Verb = "runas"
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }
}

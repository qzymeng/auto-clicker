using System.Diagnostics;
using AutoFlow.Core.Scheduling;

namespace AutoFlow.Windows.Scheduling;

public sealed class TaskSchedulerStartupService : IBootStartupService
{
    private const string TaskName = "AutoFlow";
    private const string SchtasksPath = "schtasks.exe";

    private readonly string _executablePath;

    public TaskSchedulerStartupService()
        : this(Environment.ProcessPath ?? "AutoFlow.App.exe")
    {
    }

    public TaskSchedulerStartupService(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _executablePath = executablePath;
    }

    public bool IsRegistered()
    {
        try
        {
            var result = RunSchtasks($"/query /tn {TaskName} /fo csv /nh");
            return result.ExitCode == 0 && result.Output.Contains(TaskName, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public void Register()
    {
        var arguments = $"/create /tn {TaskName} /sc onlogon /tr \"\\\"{_executablePath}\\\" --autostart\" /f";
        var result = RunSchtasks(arguments);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"注册开机启动失败：{result.Output}");
        }
    }

    public void Unregister()
    {
        var result = RunSchtasks($"/delete /tn {TaskName} /f");
        if (result.ExitCode != 0)
        {
            // 任务不存在时也返回非零，忽略
            if (!result.Output.Contains("系统找不到", StringComparison.OrdinalIgnoreCase) &&
                !result.Output.Contains("not found", StringComparison.OrdinalIgnoreCase) &&
                !result.Output.Contains("找不到", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"注销开机启动失败：{result.Output}");
            }
        }
    }

    private static (int ExitCode, string Output) RunSchtasks(string arguments)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = SchtasksPath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        process.Start();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, output);
    }
}

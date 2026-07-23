using AutoFlow.Core.Scheduling;
using Microsoft.Win32;
using System.Runtime.Versioning;

namespace AutoFlow.Windows.Scheduling;

[SupportedOSPlatform("windows")]
public sealed class CurrentUserStartupService : IBootStartupService
{
    internal const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "AutoFlow";

    private readonly string _executablePath;
    private readonly IStartupRegistry _registry;
    private bool _runAsAdmin;

    public CurrentUserStartupService(bool runAsAdmin = false)
        : this(Environment.ProcessPath ?? "AutoFlow.App.exe", runAsAdmin)
    {
    }

    public CurrentUserStartupService(string executablePath, bool runAsAdmin = false)
        : this(executablePath, runAsAdmin, new WindowsStartupRegistry())
    {
    }

    internal CurrentUserStartupService(string executablePath, bool runAsAdmin, IStartupRegistry registry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _executablePath = Path.GetFullPath(executablePath);
        _runAsAdmin = runAsAdmin;
    }

    private string StartupCommand => _runAsAdmin
        ? $"\"{_executablePath}\" --autostart --admin"
        : $"\"{_executablePath}\" --autostart";

    public bool IsRegistered() =>
        string.Equals(
            _registry.GetValue(RunKeyPath, ValueName),
            StartupCommand,
            StringComparison.OrdinalIgnoreCase);

    public void Register() =>
        _registry.SetValue(RunKeyPath, ValueName, StartupCommand);

    public void Unregister() =>
        _registry.DeleteValue(RunKeyPath, ValueName);

    public void SetRunAsAdmin(bool runAsAdmin)
    {
        _runAsAdmin = runAsAdmin;
    }
}

internal interface IStartupRegistry
{
    string? GetValue(string keyPath, string valueName);

    void SetValue(string keyPath, string valueName, string value);

    void DeleteValue(string keyPath, string valueName);
}

[SupportedOSPlatform("windows")]
internal sealed class WindowsStartupRegistry : IStartupRegistry
{
    public string? GetValue(string keyPath, string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: false);
        return key?.GetValue(valueName) as string;
    }

    public void SetValue(string keyPath, string valueName, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开当前用户的开机启动配置。");
        key.SetValue(valueName, value, RegistryValueKind.String);
    }

    public void DeleteValue(string keyPath, string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}

using AutoFlow.Core.Scheduling;
using Microsoft.Win32;
using System.Runtime.Versioning;

namespace AutoFlow.Windows.Scheduling;

[SupportedOSPlatform("windows")]
public sealed class CurrentUserStartupService : IBootStartupService
{
    internal const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "AutoFlow";

    private readonly string _startupCommand;
    private readonly IStartupRegistry _registry;

    public CurrentUserStartupService()
        : this(Environment.ProcessPath ?? "AutoFlow.App.exe")
    {
    }

    public CurrentUserStartupService(string executablePath)
        : this(executablePath, new WindowsStartupRegistry())
    {
    }

    internal CurrentUserStartupService(string executablePath, IStartupRegistry registry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _startupCommand = $"\"{Path.GetFullPath(executablePath)}\" --autostart";
    }

    public bool IsRegistered() =>
        string.Equals(
            _registry.GetValue(RunKeyPath, ValueName),
            _startupCommand,
            StringComparison.OrdinalIgnoreCase);

    public void Register() =>
        _registry.SetValue(RunKeyPath, ValueName, _startupCommand);

    public void Unregister() =>
        _registry.DeleteValue(RunKeyPath, ValueName);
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

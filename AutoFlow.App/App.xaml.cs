using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using AutoFlow.App.Diagnostics;
using AutoFlow.App.Editor;
using AutoFlow.App.ViewModels;
using AutoFlow.Core.Configuration;
using AutoFlow.Core.Localization;
using AutoFlow.Core.Logging;
using AutoFlow.Infrastructure.Localization;
using AutoFlow.Storage.Configuration;
using AutoFlow.Storage.Logging;
using AutoFlow.Storage.Presets;
using AutoFlow.Storage.Paths;
using AutoFlow.Storage.Backup;
using AutoFlow.Storage.Recovery;
using System.Windows.Threading;
using AutoFlow.App.Release;
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Scheduling;

namespace AutoFlow.App;

public partial class App : Application
{
    private IAutoFlowLogger? _logger;
    private ApplicationSessionMarker? _sessionMarker;
    internal static string? SessionMarkerPath { get; private set; }
    private bool _startupCompleted;
    private bool _fatalExceptionSeen;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        ILocalizationService localizationService = new ResourceLocalizationService("zh-CN");

        if (e.Args.Any(argument => string.Equals(
                argument,
                "--release-smoke-test",
                StringComparison.OrdinalIgnoreCase)))
        {
            var exitCode = ReleaseSmokeTest.RunAsync().GetAwaiter().GetResult();
            // 诊断模式没有窗口；显式结束进程，避免 WPF Dispatcher 在宿主环境中继续等待消息。
            Environment.Exit(exitCode);
            return;
        }

        try
        {
            var dataPaths = ApplicationDataPathResolver.ResolveDefault();
            SessionMarkerPath = Path.Combine(dataPaths.ConfigDirectory, ".session.json");
            _sessionMarker = new ApplicationSessionMarker(SessionMarkerPath);
            var sessionStart = _sessionMarker.Start();
            var logger = LocalFileLogger.Create(dataPaths);
            _logger = logger;
            logger.Log(
                LogLevel.Information,
                "app.started",
                $"AutoFlow 已启动。日志目录：{Path.GetDirectoryName(logger.TextLogPath)}");

            var configurationService = JsonConfigurationService.Create(dataPaths);
            var applicationVersion = typeof(App).Assembly.GetName().Version?.ToString(3)
                ?? "0.0.0";
            var upgradeBackup = new UpgradeBackupService().CreateIfNeeded(
                dataPaths,
                "legacy",
                applicationVersion);
            if (upgradeBackup is not null)
            {
                logger.Log(
                    LogLevel.Information,
                    "data.upgrade-backup-created",
                    $"升级前数据备份已创建：{upgradeBackup}");
            }

            var loadResult = configurationService.LoadAsync().GetAwaiter().GetResult();

            if (loadResult.InvalidBackupPath is not null)
            {
                logger.Log(
                    LogLevel.Warning,
                    "config.recovered",
                    $"配置无效，已备份并恢复默认值。备份：{loadResult.InvalidBackupPath}");
            }
            else if (loadResult.CreatedDefault)
            {
                logger.Log(
                    LogLevel.Information,
                    "config.created",
                    $"已创建默认配置：{configurationService.ConfigurationPath}");
            }

            var configuration = loadResult.Configuration;
            logger.Log(
                LogLevel.Information,
                "config.loaded",
                $"配置已加载。语言：{configuration.Language}；录制倒计时：{configuration.Recording.CountdownSeconds} 秒；日志保留：{configuration.Logs.RetentionDays} 天。");

            localizationService = new ResourceLocalizationService(configuration.Language);
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(
                localizationService.CurrentCultureName);

            if (localizationService.UsedFallback)
            {
                logger.Log(
                    LogLevel.Warning,
                    "localization.fallback",
                    $"语言 {localizationService.RequestedCultureName} 暂不支持，已回退到 {localizationService.CurrentCultureName}。");
            }
            else
            {
                logger.Log(
                    LogLevel.Information,
                    "localization.loaded",
                    $"已加载界面语言：{localizationService.CurrentCultureName}。");
            }

            var isInputTestMode = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--input-test",
                    StringComparison.OrdinalIgnoreCase));
            var isExecutionTestMode = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--execution-test",
                    StringComparison.OrdinalIgnoreCase));
            var isEditorTestMode = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--editor-test",
                    StringComparison.OrdinalIgnoreCase));
            var isRecordingTestMode = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--recording-test",
                    StringComparison.OrdinalIgnoreCase));
            var isAutoStart = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--autostart",
                    StringComparison.OrdinalIgnoreCase));
            var isAdminStart = e.Args.Any(
                argument => string.Equals(
                    argument,
                    "--admin",
                    StringComparison.OrdinalIgnoreCase));

            // Check if RunAsAdministrator is enabled in config and restart with elevation if needed.
            // Skip if --admin flag was already processed (to avoid double UAC prompt).
            if (configuration.RunAsAdministrator && !IsRunningAsAdministrator() && !isAdminStart)
            {
                logger.Log(
                    LogLevel.Information,
                    "startup.admin-config-elevation",
                    "配置要求管理员权限，正在请求提升。");
                RestartAsAdministrator();
                Shutdown();
                return;
            }

            // Request elevation if --admin flag is present and not already running as admin.
            if (isAdminStart && !IsRunningAsAdministrator())
            {
                logger.Log(
                    LogLevel.Information,
                    "startup.admin-elevation",
                    "正在请求管理员权限提升。");
                RestartAsAdministrator();
                Shutdown();
                return;
            }

            if (isRecordingTestMode)
            {
                logger.Log(
                    LogLevel.Warning,
                    "diagnostics.recording-test.started",
                    "用户显式启动了全局键鼠录制诊断窗口。");
                MainWindow = new RecordingTestWindow(
                    new RecordingTestViewModel(localizationService));
            }
            else if (isEditorTestMode)
            {
                logger.Log(
                    LogLevel.Information,
                    "diagnostics.editor-test.started",
                    "用户显式启动了内存动作编辑器测试窗口。");
                MainWindow = new ActionEditorWindow(localizationService);
            }
            else if (isExecutionTestMode)
            {
                logger.Log(
                    LogLevel.Warning,
                    "diagnostics.execution-test.started",
                    "用户显式启动了隔离执行引擎测试窗口。");
                MainWindow = new ExecutionTestWindow(localizationService, logger);
            }
            else if (isInputTestMode)
            {
                logger.Log(
                    LogLevel.Warning,
                    "diagnostics.input-test.started",
                    "用户显式启动了隔离键鼠输入测试窗口。");
                MainWindow = new InputTestWindow(
                    new MouseInputService(),
                    new KeyboardInputService(),
                    new InputTestViewModel(localizationService));
            }
            else
            {
                var presetRepository = JsonPresetRepository.Create(
                    dataPaths,
                    applicationVersion);
                logger.Log(
                    LogLevel.Information,
                    "presets.repository.ready",
                    $"预设目录已就绪：{presetRepository.PresetsDirectory}");
                MainWindow = new MainWindow(
                    localizationService,
                    presetRepository,
                    configuration,
                    configurationService,
                    new CurrentUserStartupService(configuration.RunAsAdministrator),
                    logger,
                    dataPaths,
                    isAutoStart);
            }

            MainWindow.Show();
            _startupCompleted = true;
            if (loadResult.InvalidBackupPath is not null)
            {
                _ = Dispatcher.BeginInvoke(() => MessageBox.Show(
                    MainWindow,
                    string.Format(
                        CultureInfo.CurrentCulture,
                        localizationService.GetString("ConfigurationRecoveredMessage"),
                        loadResult.InvalidBackupPath),
                    localizationService.GetString("ConfigurationRecoveredTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning));
            }
            else if (sessionStart.PreviousSessionCrashed)
            {
                _ = Dispatcher.BeginInvoke(() => MessageBox.Show(
                    MainWindow,
                    localizationService.GetString("PreviousCrashMessage"),
                    localizationService.GetString("PreviousCrashTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning));
            }
            else if (dataPaths.HasReadOnlyPortableData)
            {
                _ = Dispatcher.BeginInvoke(() => MessageBox.Show(
                    MainWindow,
                    string.Format(
                        CultureInfo.CurrentCulture,
                        localizationService.GetString("ReadOnlyPortableDataMessage"),
                        dataPaths.ReadOnlyPortableRoot,
                        dataPaths.RootDirectory),
                    localizationService.GetString("ReadOnlyPortableDataTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning));
            }
        }
        catch (Exception exception)
        {
            _fatalExceptionSeen = true;
            Trace.TraceError("AutoFlow 启动失败：{0}", exception);
            MessageBox.Show(
                localizationService.GetString("StartupFailureMessage"),
                localizationService.GetString("StartupFailureTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_logger is not null)
        {
            try
            {
                _logger.Log(LogLevel.Information, "app.stopped", "AutoFlow 已正常退出。");
                _logger.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                Trace.TraceError("AutoFlow 日志关闭失败：{0}", exception);
            }
        }

        if (_startupCompleted && !_fatalExceptionSeen)
        {
            try
            {
                _sessionMarker?.Complete();
            }
            catch (Exception exception)
            {
                Trace.TraceError("AutoFlow 会话标记清理失败：{0}", exception);
            }
        }

        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        _fatalExceptionSeen = true;
        TryLogUnhandled("app.dispatcher-unhandled", e.Exception);
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        _fatalExceptionSeen = true;
        TryLogUnhandled(
            "app.domain-unhandled",
            e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));
    }

    private void OnUnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs e)
    {
        TryLogUnhandled("app.task-unobserved", e.Exception);
        e.SetObserved();
    }

    private void TryLogUnhandled(string eventId, Exception exception)
    {
        try
        {
            _logger?.Log(
                LogLevel.Error,
                eventId,
                $"AutoFlow 捕获到未处理异常。版本：{typeof(App).Assembly.GetName().Version}",
                exception);
        }
        catch
        {
            Trace.TraceError("AutoFlow 未处理异常：{0}", exception);
        }
    }

    internal static bool IsRunningAsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    private static void RestartAsAdministrator()
    {
        // Clean up session marker before restart to avoid false "abnormal exit" detection.
        try
        {
            if (SessionMarkerPath is not null && System.IO.File.Exists(SessionMarkerPath))
            {
                System.IO.File.Delete(SessionMarkerPath);
            }
        }
        catch
        {
            // Best effort - don't prevent restart if cleanup fails.
        }

        var exePath = Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath is not null)
        {
            try
            {
                Process.Start(new ProcessStartInfo(exePath)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // User cancelled UAC prompt.
            }
        }
    }
}

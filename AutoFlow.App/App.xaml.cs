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
using AutoFlow.Windows.Input;
using AutoFlow.Windows.Scheduling;

namespace AutoFlow.App;

public partial class App : Application
{
    private IAutoFlowLogger? _logger;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ILocalizationService localizationService = new ResourceLocalizationService("zh-CN");

        try
        {
            var logger = LocalFileLogger.CreateDefault();
            _logger = logger;
            logger.Log(
                LogLevel.Information,
                "app.started",
                $"AutoFlow 已启动。日志目录：{Path.GetDirectoryName(logger.TextLogPath)}");

            var configurationService = JsonConfigurationService.CreateDefault();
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
                var applicationVersion = typeof(App).Assembly.GetName().Version?.ToString(3)
                    ?? "0.0.0";
                var presetRepository = JsonPresetRepository.CreateDefault(applicationVersion);
                logger.Log(
                    LogLevel.Information,
                    "presets.repository.ready",
                    $"预设目录已就绪：{presetRepository.PresetsDirectory}");
                MainWindow = new MainWindow(
                    localizationService,
                    presetRepository,
                    configuration,
                    configurationService,
                    new CurrentUserStartupService(),
                    logger,
                    isAutoStart);
            }

            MainWindow.Show();
        }
        catch (Exception exception)
        {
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

        base.OnExit(e);
    }
}

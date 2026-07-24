using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using AutoFlow.App.Settings;
using AutoFlow.Core.HotKeys;
using AutoFlow.Core.Product;

namespace AutoFlow.Tests;

[TestClass]
[DoNotParallelize]
public sealed class SettingsPageViewTests
{
    [TestMethod]
    public void Measure_WithHotKeyItems_DoesNotThrowBindingException()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var application = Application.Current ?? new Application();
                // Merge the FluentTheme so all styles are available.
                var themeUri = new Uri("pack://application:,,,/AutoFlow.App;component/Themes/FluentTheme.xaml", UriKind.Absolute);
                application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = themeUri });
                // Ensure BooleanToVisibilityConverter is registered under the key the XAML expects.
                application.Resources["BoolToVis"] = new BooleanToVisibilityConverter();
                var view = new SettingsPageView
                {
                    DataContext = new TestDataContext()
                };
                view.Measure(new Size(1000, 1200));
                view.Arrange(new Rect(0, 0, 1000, 1200));
                view.UpdateLayout();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.IsNull(failure, failure?.ToString());
    }

    private sealed class TestDataContext
    {
        public string Heading { get; set; } = "设置";
        public string Description { get; set; } = "描述";
        public string GeneralSectionTitle { get; set; } = "常规";
        public string LanguageLabel { get; set; } = "语言";
        public string RestartRequiredLabel { get; set; } = "需要重启";
        public string RecordingSectionTitle { get; set; } = "录制";
        public string LogsSectionTitle { get; set; } = "日志";
        public string StartupSectionTitle { get; set; } = "启动";
        public string HotKeysSectionTitle { get; set; } = "快捷键";
        public string HotKeysDescription { get; set; } = "说明";
        public string CloseBehaviorLabel { get; set; } = "关闭行为";
        public string CountdownLabel { get; set; } = "倒计时";
        public string RecordingModeLabel { get; set; } = "录制模式";
        public string RecordingPrecisionLabel { get; set; } = "录制精度";
        public string RetentionDaysLabel { get; set; } = "保留天数";
        public string MaximumScreenshotsLabel { get; set; } = "最大截图";
        public string StartupLabel { get; set; } = "启动";
        public string StartupDescription { get; set; } = "描述";
        public string AdminStartupLabel { get; set; } = "管理员";
        public string AdminStartupDescription { get; set; } = "描述";
        public string SaveButtonText { get; set; } = "保存";
        public string DiscardButtonText { get; set; } = "放弃";
        public string ResetHotKeysText { get; set; } = "重置";
        public string HotKeyClearText { get; set; } = "清除";
        public string AboutSectionTitle { get; set; } = "关于";
        public string AboutProductVersionLabel { get; set; } = "版本";
        public string AboutDataModeLabel { get; set; } = "模式";
        public string AboutDataDirectoryLabel { get; set; } = "目录";
        public string AboutRuntimeLabel { get; set; } = "运行时";
        public string CopyDiagnosticsText { get; set; } = "复制";
        public string OpenDataDirectoryText { get; set; } = "打开";
        public string CreateBackupText { get; set; } = "备份";
        public string RestartBannerMessage { get; set; } = "需要重启";
        public string RestartNowText { get; set; } = "立即重启";
        public string RestartLaterText { get; set; } = "稍后";
        public string ChangeCountText { get; set; } = "2 项修改";
        public string ErrorMessage { get; set; } = "";
        public string StatusMessage { get; set; } = "";
        public bool HasChanges { get; set; }
        public bool ShowActionBar { get; set; }
        public bool HasError { get; set; }
        public bool HasStatus { get; set; }
        public bool ShowRestartBanner { get; set; }
        public bool NeedsRestart { get; set; }
        public bool LanguageNeedsRestart { get; set; }
        public bool AdminStartupNeedsRestart { get; set; }
        public bool HasProductDiagnostics { get; set; } = true;
        public bool IsStartupEnabled { get; set; }
        public bool IsAdminStartup { get; set; }
        public string SelectedLanguage { get; set; } = "zh-CN";
        public int CountdownSeconds { get; set; } = 3;
        public int RetentionDays { get; set; } = 30;
        public int MaximumFailureScreenshotsPerPreset { get; set; } = 100;
        public ProductDiagnostics? ProductDiagnostics { get; set; } = new ProductDiagnostics(
            "1.0.0", "1.0.0.0", ".NET 10.0", "Windows 11", "x64", "便携模式", "C:\\Data", "C:\\Logs");
        public IReadOnlyList<HotKeySettingItemViewModel> HotKeyItems { get; set; } =
        [
            new(HotKeyDefaults.Create()[0], "开始任务")
        ];
        public IReadOnlyList<SettingOption<AutoFlow.Core.Configuration.CloseBehavior>> CloseBehaviorOptions { get; set; } =
        [
            new(AutoFlow.Core.Configuration.CloseBehavior.Exit, "退出"),
            new(AutoFlow.Core.Configuration.CloseBehavior.MinimizeToTray, "托盘")
        ];
        public IReadOnlyList<SettingOption<AutoFlow.Core.Configuration.RecordingMode>> RecordingModeOptions { get; set; } =
        [
            new(AutoFlow.Core.Configuration.RecordingMode.KeyPositions, "关键位置"),
            new(AutoFlow.Core.Configuration.RecordingMode.FullTrajectory, "完整轨迹")
        ];
        public IReadOnlyList<SettingOption<AutoFlow.Core.Configuration.RecordingPrecision>> RecordingPrecisionOptions { get; set; } =
        [
            new(AutoFlow.Core.Configuration.RecordingPrecision.Standard, "标准")
        ];
        public IReadOnlyList<SettingOption<string>> LanguageOptions { get; set; } =
        [
            new("zh-CN", "简体中文"),
            new("en-US", "English")
        ];
        public AutoFlow.Core.Configuration.CloseBehavior SelectedCloseBehavior { get; set; } = AutoFlow.Core.Configuration.CloseBehavior.Exit;
        public AutoFlow.Core.Configuration.RecordingMode SelectedRecordingMode { get; set; } = AutoFlow.Core.Configuration.RecordingMode.KeyPositions;
        public AutoFlow.Core.Configuration.RecordingPrecision SelectedRecordingPrecision { get; set; } = AutoFlow.Core.Configuration.RecordingPrecision.Standard;
    }
}

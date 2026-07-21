using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using AutoFlow.App.Settings;
using AutoFlow.Core.HotKeys;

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
                application.Resources["SurfaceBrush"] = Brushes.White;
                application.Resources["DividerBrush"] = Brushes.LightGray;
                application.Resources["SecondaryTextBrush"] = Brushes.Gray;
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
        public IReadOnlyList<HotKeySettingItemViewModel> HotKeyItems { get; } =
        [
            new(HotKeyDefaults.Create()[0], "开始任务")
        ];
    }
}

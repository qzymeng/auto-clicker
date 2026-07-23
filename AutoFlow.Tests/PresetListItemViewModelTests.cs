using System.Globalization;
using AutoFlow.App.Presets;
using AutoFlow.Core.Automation.Presets;

namespace AutoFlow.Tests;

[TestClass]
public sealed class PresetListItemViewModelTests
{
    [TestMethod]
    public void Constructor_WithDescription_FormatsPreviewAndDates()
    {
        var summary = new PresetSummary(
            Guid.NewGuid(),
            "每日签到",
            "打开浏览器并完成签到",
            "",
            new DateTimeOffset(2026, 7, 12, 8, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 18, 13, 45, 0, TimeSpan.Zero));

        var item = new PresetListItemViewModel(
            summary,
            "暂无说明",
            "最近修改 {0:g}",
            "创建于 {0:g}",
            CultureInfo.GetCultureInfo("zh-CN"),
            TimeZoneInfo.Utc);

        Assert.AreSame(summary, item.Summary);
        Assert.AreEqual("每日签到", item.Name);
        Assert.AreEqual("打开浏览器并完成签到", item.DescriptionPreview);
        Assert.AreEqual("最近修改 2026/7/18 13:45", item.UpdatedText);
        Assert.AreEqual("创建于 2026/7/12 08:30", item.CreatedText);
    }

    [TestMethod]
    public void Constructor_WithoutDescription_UsesLocalizedFallback()
    {
        var timestamp = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        var summary = new PresetSummary(
            Guid.NewGuid(),
            "无说明预设",
            "  ",
            "",
            timestamp,
            timestamp);

        var item = new PresetListItemViewModel(
            summary,
            "暂无说明",
            "最近修改 {0:g}",
            "创建于 {0:g}",
            CultureInfo.GetCultureInfo("zh-CN"),
            TimeZoneInfo.Utc);

        Assert.AreEqual("暂无说明", item.DescriptionPreview);
        Assert.IsTrue(item.UsesDescriptionFallback);
    }
}

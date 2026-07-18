using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Windows;

namespace AutoFlow.Tests;

[TestClass]
public sealed class WindowTargetMatcherTests
{
    [TestMethod]
    public void Match_WithContainsTitleAndStableIdentity_ReturnsUniqueWindow()
    {
        var target = new WindowTargetDefinition
        {
            ProcessName = "notepad",
            WindowClassName = "Notepad",
            WindowTitle = "工作记录",
            TitleMatchMode = WindowTitleMatchMode.Contains
        };
        var expected = CreateSnapshot(new IntPtr(1), "notepad", "Notepad", "工作记录 - 记事本");

        var result = WindowTargetMatcher.Match(target,
        [
            expected,
            CreateSnapshot(new IntPtr(2), "explorer", "CabinetWClass", "工作记录")
        ]);

        Assert.AreEqual(WindowTargetMatchStatus.Matched, result.Status);
        Assert.AreSame(expected, result.Window);
    }

    [TestMethod]
    public void Match_WithExactTitle_DoesNotAcceptContainsOnlyTitle()
    {
        var target = new WindowTargetDefinition
        {
            ProcessName = "notepad",
            WindowTitle = "工作记录",
            TitleMatchMode = WindowTitleMatchMode.Exact
        };

        var result = WindowTargetMatcher.Match(target,
        [
            CreateSnapshot(new IntPtr(1), "notepad", "Notepad", "工作记录 - 记事本")
        ]);

        Assert.AreEqual(WindowTargetMatchStatus.NotFound, result.Status);
    }

    [TestMethod]
    public void Match_WhenMultipleWindowsMatch_ReturnsAmbiguousInsteadOfGuessing()
    {
        var target = new WindowTargetDefinition
        {
            ProcessName = "notepad",
            WindowTitle = "记事本",
            TitleMatchMode = WindowTitleMatchMode.Contains
        };

        var result = WindowTargetMatcher.Match(target,
        [
            CreateSnapshot(new IntPtr(1), "notepad", "Notepad", "甲 - 记事本"),
            CreateSnapshot(new IntPtr(2), "notepad", "Notepad", "乙 - 记事本")
        ]);

        Assert.AreEqual(WindowTargetMatchStatus.Ambiguous, result.Status);
        Assert.IsNull(result.Window);
        Assert.HasCount(2, result.Candidates);
    }

    [TestMethod]
    public void Match_WithStableIdentityAndNoTitle_AcceptsChangedDocumentTitle()
    {
        var target = new WindowTargetDefinition
        {
            ExecutablePath = @"C:\Apps\notepad.exe",
            ProcessName = "notepad",
            WindowClassName = "Notepad",
            WindowTitle = string.Empty
        };
        var expected = CreateSnapshot(
            new IntPtr(1), "notepad", "Notepad", "编辑后的新标题 - 记事本");

        var result = WindowTargetMatcher.Match(target, [expected]);

        Assert.AreEqual(WindowTargetMatchStatus.Matched, result.Status);
        Assert.AreSame(expected, result.Window);
    }

    [TestMethod]
    public void Match_WithIgnoredTitle_AcceptsChangedDocumentTitle()
    {
        var target = new WindowTargetDefinition
        {
            ExecutablePath = @"C:\Apps\notepad.exe",
            ProcessName = "notepad",
            WindowClassName = "Notepad",
            WindowTitle = "未保存 - 记事本",
            TitleMatchMode = WindowTitleMatchMode.Ignore
        };
        var expected = CreateSnapshot(
            new IntPtr(1), "notepad", "Notepad", "编辑后的标题 - 记事本");

        var result = WindowTargetMatcher.Match(target, [expected]);

        Assert.AreEqual(WindowTargetMatchStatus.Matched, result.Status);
        Assert.AreSame(expected, result.Window);
    }

    [TestMethod]
    public void HitTest_WithOverlappingWindows_SelectsFirstWindowInZOrder()
    {
        var topmost = CreateSnapshot(new IntPtr(1), "top", "TopClass", "顶层窗口") with
        {
            OuterBounds = new WindowClientBounds(0, 0, 500, 500)
        };
        var covered = CreateSnapshot(new IntPtr(2), "bottom", "BottomClass", "底层窗口") with
        {
            OuterBounds = new WindowClientBounds(0, 0, 500, 500)
        };

        var selected = WindowHitTester.FindTopmostAtPoint([topmost, covered], 200, 200);

        Assert.AreSame(topmost, selected);
    }

    private static WindowSnapshot CreateSnapshot(
        IntPtr handle,
        string processName,
        string className,
        string title) => new(
            handle,
            title,
            className,
            processName,
            $@"C:\Apps\{processName}.exe",
            new WindowClientBounds(100, 100, 800, 600));
}

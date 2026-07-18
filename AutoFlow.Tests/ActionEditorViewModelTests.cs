using AutoFlow.App.Editor;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Input;
using AutoFlow.Infrastructure.Localization;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ActionEditorViewModelTests
{
    [TestMethod]
    public void AppendRecordedActions_WrapsSessionInRootGroupAndMarksPresetDirty()
    {
        var existing = new DelayAction { Name = "已有动作", DurationMs = 100 };
        var first = new KeyboardAction
        {
            Name = "录制按键按下 1",
            Source = ActionSource.Recording,
            Operation = KeyboardOperation.KeyDown,
            Key = VirtualKey.A
        };
        var second = new KeyboardAction
        {
            Name = "录制按键释放 1",
            Source = ActionSource.Recording,
            Operation = KeyboardOperation.KeyUp,
            Key = VirtualKey.A
        };
        var viewModel = CreateViewModel(CreatePreset(existing));

        var appended = viewModel.AppendRecordedActions([first, second]);

        Assert.AreEqual(2, appended);
        Assert.HasCount(2, viewModel.Actions);
        var group = Assert.IsInstanceOfType<ActionGroup>(viewModel.Preset.Actions[1]);
        Assert.AreEqual("录制动作组 1", group.Name);
        Assert.AreEqual(ActionSource.Recording, group.Source);
        Assert.HasCount(2, group.Actions);
        Assert.AreSame(first, group.Actions[0]);
        Assert.AreSame(second, group.Actions[1]);
        Assert.AreSame(group, viewModel.SelectedItem?.Action);
        Assert.IsTrue(viewModel.IsDirty);
    }

    [TestMethod]
    public void AppendRecordedActions_AcrossSessions_UsesStableIncreasingGroupNumbers()
    {
        var viewModel = CreateViewModel(CreatePreset());

        viewModel.AppendRecordedActions([new DelayAction { Name = "第一段", DurationMs = 10 }]);
        viewModel.AppendRecordedActions([new DelayAction { Name = "第二段", DurationMs = 20 }]);

        Assert.AreEqual("录制动作组 1", viewModel.Actions[0].Name);
        Assert.AreEqual("录制动作组 2", viewModel.Actions[1].Name);
        Assert.IsTrue(viewModel.DeleteSelected());
        viewModel.AppendRecordedActions([new DelayAction { Name = "第三段", DurationMs = 30 }]);
        Assert.AreEqual("录制动作组 3", viewModel.SelectedItem?.Name);
    }

    [TestMethod]
    public void AppendRecordedActions_WhenEmpty_DoesNotChangePreset()
    {
        var viewModel = CreateViewModel(CreatePreset());

        var appended = viewModel.AppendRecordedActions([]);

        Assert.AreEqual(0, appended);
        Assert.HasCount(0, viewModel.Actions);
        Assert.IsFalse(viewModel.IsDirty);
    }

    [TestMethod]
    public void DirtyState_TracksPresetAndActionChangesAndCanBeResetAfterSave()
    {
        var delay = new DelayAction { Name = "等待", DurationMs = 100 };
        var preset = CreatePreset(delay);
        preset.Description = "原说明";
        var viewModel = CreateViewModel(preset);

        Assert.IsFalse(viewModel.IsDirty);

        viewModel.PresetName = "新名称";
        Assert.IsTrue(viewModel.IsDirty);
        Assert.AreEqual("新名称", preset.Name);

        viewModel.MarkSaved();
        Assert.IsFalse(viewModel.IsDirty);

        viewModel.PresetDescription = "新说明";
        Assert.IsTrue(viewModel.IsDirty);
        Assert.AreEqual("新说明", preset.Description);

        viewModel.MarkSaved();
        var item = Assert.IsInstanceOfType<DelayActionEditorItemViewModel>(viewModel.SelectedItem);
        item.DurationMs = 250;
        Assert.IsTrue(viewModel.IsDirty);

        viewModel.MarkSaved();
        viewModel.AddAction(EditorActionKind.Delay);
        Assert.IsTrue(viewModel.IsDirty);

        viewModel.MarkSaved();
        Assert.IsTrue(viewModel.MoveSelected(-1));
        Assert.IsTrue(viewModel.IsDirty);

        viewModel.MarkSaved();
        Assert.IsTrue(viewModel.DeleteSelected());
        Assert.IsTrue(viewModel.IsDirty);
    }

    [TestMethod]
    public void Constructor_WithExistingGroup_BuildsHierarchyAndSelectsFirstAction()
    {
        var delay = new DelayAction { Name = "等待", DurationMs = 500 };
        var child = new TextInputAction { Name = "输入", Text = "AutoFlow" };
        var group = new ActionGroup { Name = "登录", Actions = [child] };
        var preset = CreatePreset(delay, group);

        var viewModel = CreateViewModel(preset);

        Assert.HasCount(2, viewModel.Actions);
        Assert.AreSame(delay, viewModel.Actions[0].Action);
        Assert.AreSame(viewModel.Actions[0], viewModel.SelectedItem);
        Assert.HasCount(1, viewModel.Actions[1].Children);
        Assert.AreSame(group, viewModel.Actions[1].Children[0].Parent?.Action);
        Assert.AreSame(child, viewModel.Actions[1].Children[0].Action);
    }

    [TestMethod]
    public void AddAction_WhenGroupSelected_AddsChildAndSynchronizesPreset()
    {
        var group = new ActionGroup { Name = "分组" };
        var preset = CreatePreset(group);
        var viewModel = CreateViewModel(preset);
        viewModel.SelectedItem = viewModel.Actions[0];

        viewModel.AddAction(EditorActionKind.TextInput);

        var added = Assert.IsInstanceOfType<TextInputActionEditorItemViewModel>(
            viewModel.SelectedItem);
        Assert.AreSame(viewModel.Actions[0], added.Parent);
        Assert.AreEqual("示例文本", added.Text);
        Assert.AreSame(added.Action, group.Actions[0]);
    }

    [TestMethod]
    public void DeleteSelected_SelectsAdjacentActionAndRemovesModel()
    {
        var first = new DelayAction { Name = "第一步", DurationMs = 10 };
        var second = new DelayAction { Name = "第二步", DurationMs = 20 };
        var preset = CreatePreset(first, second);
        var viewModel = CreateViewModel(preset);
        viewModel.SelectedItem = viewModel.Actions[0];

        var deleted = viewModel.DeleteSelected();

        Assert.IsTrue(deleted);
        Assert.HasCount(1, preset.Actions);
        Assert.AreSame(second, preset.Actions[0]);
        Assert.AreSame(second, viewModel.SelectedItem?.Action);
    }

    [TestMethod]
    public void MoveSelected_WithinOwner_ReordersViewAndModel()
    {
        var first = new DelayAction { Name = "第一步", DurationMs = 10 };
        var second = new DelayAction { Name = "第二步", DurationMs = 20 };
        var preset = CreatePreset(first, second);
        var viewModel = CreateViewModel(preset);
        viewModel.SelectedItem = viewModel.Actions[1];

        var moved = viewModel.MoveSelected(-1);

        Assert.IsTrue(moved);
        Assert.AreSame(second, viewModel.Actions[0].Action);
        Assert.AreSame(second, preset.Actions[0]);
        Assert.AreEqual("1", viewModel.Actions[0].PositionText);
        Assert.AreEqual("2", viewModel.Actions[1].PositionText);
        Assert.IsFalse(viewModel.MoveSelected(-1));
    }

    [TestMethod]
    public void MoveAction_AcrossRootAndGroup_SynchronizesBothContainers()
    {
        var delay = new DelayAction { Name = "等待", DurationMs = 100 };
        var group = new ActionGroup { Name = "分组" };
        var preset = CreatePreset(delay, group);
        var viewModel = CreateViewModel(preset);

        Assert.IsTrue(viewModel.MoveAction(viewModel.Actions[0], viewModel.Actions[1]));
        Assert.HasCount(1, group.Actions);
        Assert.AreSame(delay, group.Actions[0]);

        var child = viewModel.Actions[0].Children[0];
        Assert.IsTrue(viewModel.MoveActionToRootEnd(child));
        Assert.HasCount(0, group.Actions);
        Assert.AreSame(delay, preset.Actions[1]);
    }

    [TestMethod]
    public void MoveAction_WhenGroupWouldBeNested_RejectsMove()
    {
        var first = new ActionGroup { Name = "分组一" };
        var second = new ActionGroup { Name = "分组二" };
        var viewModel = CreateViewModel(CreatePreset(first, second));

        var moved = viewModel.MoveAction(viewModel.Actions[0], viewModel.Actions[1]);

        Assert.IsFalse(moved);
        Assert.HasCount(2, viewModel.Actions);
        Assert.HasCount(0, second.Actions);
    }

    [TestMethod]
    public void ItemProperties_WhenChanged_WriteThroughAndRefreshValidation()
    {
        var textAction = new TextInputAction { Name = "输入", Text = "原始内容" };
        var viewModel = CreateViewModel(CreatePreset(textAction));
        var item = Assert.IsInstanceOfType<TextInputActionEditorItemViewModel>(
            viewModel.SelectedItem);

        item.Name = "新名称";
        item.IsEnabled = false;
        item.BeforeWaitMode = WaitMode.Fixed;
        item.BeforeWaitDurationMs = 250;
        item.FailureMode = FailureMode.Retry;
        item.MaximumRetries = 5;
        item.Text = string.Empty;

        Assert.AreEqual("新名称", textAction.Name);
        Assert.IsFalse(textAction.IsEnabled);
        Assert.AreEqual(250, textAction.BeforeWait.DurationMs);
        Assert.AreEqual(5, textAction.FailurePolicy.MaximumRetries);
        Assert.IsTrue(viewModel.HasValidationErrors);
        Assert.IsTrue(viewModel.ValidationMessages.Any(message => message.Contains("文本输入内容不能为空")));

        item.Text = "中文 AutoFlow";

        Assert.AreEqual("中文 AutoFlow", textAction.Text);
        Assert.IsFalse(viewModel.HasValidationErrors);
    }

    [TestMethod]
    public void TypeSpecificProperties_WhenChanged_UpdateUnderlyingModels()
    {
        var mouse = new MouseAction
        {
            Name = "鼠标",
            Operation = MouseOperation.Click,
            Target = CreateTarget()
        };
        var keyboard = new KeyboardAction
        {
            Name = "按键",
            Operation = KeyboardOperation.KeyDown,
            Key = VirtualKey.A
        };
        var group = new ActionGroup { Name = "分组" };
        var viewModel = CreateViewModel(CreatePreset(mouse, keyboard, group));

        var mouseItem = Assert.IsInstanceOfType<MouseActionEditorItemViewModel>(viewModel.Actions[0]);
        mouseItem.Operation = MouseOperation.Drag;
        mouseItem.TargetX = 120;
        mouseItem.EndTargetX = 420;
        mouseItem.DragDurationMs = 800;

        var keyboardItem = Assert.IsInstanceOfType<KeyboardActionEditorItemViewModel>(viewModel.Actions[1]);
        keyboardItem.Operation = KeyboardOperation.KeyUp;
        keyboardItem.Key = VirtualKey.Enter;

        var groupItem = Assert.IsInstanceOfType<ActionGroupEditorItemViewModel>(viewModel.Actions[2]);
        groupItem.LoopMode = LoopMode.FixedCount;
        groupItem.LoopCount = 4;

        Assert.AreEqual(120, mouse.Target?.X);
        Assert.AreEqual(420, mouse.EndTarget?.X);
        Assert.AreEqual(800, mouse.DragDurationMs);
        Assert.AreEqual(KeyboardOperation.KeyUp, keyboard.Operation);
        Assert.AreEqual(VirtualKey.Enter, keyboard.Key);
        Assert.AreEqual(4, group.Loop.Count);
        Assert.IsFalse(viewModel.HasValidationErrors);
    }

    [TestMethod]
    public void AddAction_ForSameKind_AssignsStableIncreasingNumbers()
    {
        var viewModel = CreateViewModel(CreatePreset());

        viewModel.AddAction(EditorActionKind.Mouse);
        var first = viewModel.SelectedItem;
        viewModel.AddAction(EditorActionKind.Mouse);
        var second = viewModel.SelectedItem;

        Assert.AreEqual("鼠标动作 1", first?.Name);
        Assert.AreEqual("鼠标动作 2", second?.Name);

        Assert.IsTrue(viewModel.MoveSelected(-1));
        Assert.AreEqual("鼠标动作 2", viewModel.Actions[0].Name);
        Assert.AreEqual("鼠标动作 1", viewModel.Actions[1].Name);

        Assert.IsTrue(viewModel.DeleteSelected());
        viewModel.AddAction(EditorActionKind.Mouse);

        Assert.AreEqual("鼠标动作 3", viewModel.SelectedItem?.Name);
    }

    [TestMethod]
    public void ConditionalProperties_FollowCurrentActionOptions()
    {
        var mouse = new MouseAction
        {
            Name = "鼠标",
            Operation = MouseOperation.Click,
            Target = CreateTarget()
        };
        var group = new ActionGroup { Name = "分组" };
        var viewModel = CreateViewModel(CreatePreset(mouse, group));
        var mouseItem = Assert.IsInstanceOfType<MouseActionEditorItemViewModel>(viewModel.Actions[0]);

        Assert.IsTrue(mouseItem.ShowsMouseButton);
        Assert.IsTrue(mouseItem.ShowsClickCount);
        Assert.IsTrue(mouseItem.ShowsTarget);
        Assert.IsFalse(mouseItem.ShowsWheelDelta);
        Assert.IsFalse(mouseItem.ShowsDragEnd);

        mouseItem.Operation = MouseOperation.Wheel;

        Assert.IsFalse(mouseItem.ShowsMouseButton);
        Assert.IsFalse(mouseItem.ShowsClickCount);
        Assert.IsFalse(mouseItem.ShowsTarget);
        Assert.IsTrue(mouseItem.ShowsWheelDelta);

        mouseItem.Operation = MouseOperation.Drag;

        Assert.IsTrue(mouseItem.ShowsMouseButton);
        Assert.IsTrue(mouseItem.ShowsTarget);
        Assert.IsTrue(mouseItem.ShowsDragEnd);
        Assert.IsTrue(mouseItem.ShowsDragDuration);

        mouseItem.BeforeWaitMode = WaitMode.Fixed;
        mouseItem.AfterWaitMode = WaitMode.Random;
        mouseItem.FailureMode = FailureMode.Retry;

        Assert.IsTrue(mouseItem.ShowsBeforeFixedWait);
        Assert.IsFalse(mouseItem.ShowsBeforeRandomWait);
        Assert.IsFalse(mouseItem.ShowsAfterFixedWait);
        Assert.IsTrue(mouseItem.ShowsAfterRandomWait);
        Assert.IsTrue(mouseItem.ShowsRetrySettings);

        var groupItem = Assert.IsInstanceOfType<ActionGroupEditorItemViewModel>(viewModel.Actions[1]);
        groupItem.LoopMode = LoopMode.FixedCount;
        Assert.IsTrue(groupItem.ShowsLoopCount);
        Assert.IsFalse(groupItem.ShowsLoopDuration);
        groupItem.LoopMode = LoopMode.Duration;
        Assert.IsFalse(groupItem.ShowsLoopCount);
        Assert.IsTrue(groupItem.ShowsLoopDuration);
    }

    [TestMethod]
    public void ApplyPickedPosition_UpdatesTargetOrDragEndIndependently()
    {
        var mouse = new MouseAction
        {
            Name = "拖拽",
            Operation = MouseOperation.Drag,
            Target = CreateTarget(),
            EndTarget = CreateTarget()
        };
        var viewModel = CreateViewModel(CreatePreset(mouse));
        var item = Assert.IsInstanceOfType<MouseActionEditorItemViewModel>(viewModel.SelectedItem);
        var picked = new TargetPosition
        {
            MonitorDeviceName = "DISPLAY2",
            X = 300,
            Y = 400,
            RecordedWidth = 2560,
            RecordedHeight = 1440,
            DpiX = 144,
            DpiY = 144
        };

        item.ApplyPickedPosition(picked, isDragEnd: false);

        Assert.AreEqual("DISPLAY2", mouse.Target?.MonitorDeviceName);
        Assert.AreEqual(300, mouse.Target?.X);
        Assert.AreEqual(10, mouse.EndTarget?.X);

        item.ApplyPickedPosition(picked, isDragEnd: true);

        Assert.AreEqual("DISPLAY2", mouse.EndTarget?.MonitorDeviceName);
        Assert.AreEqual(300, mouse.EndTarget?.X);
        Assert.AreNotSame(picked, mouse.EndTarget);
    }

    [TestMethod]
    public void DragPreview_UsesChildSourceAndDescribesActualDropPlacement()
    {
        var child = new DelayAction { Name = "子动作", DurationMs = 100 };
        var group = new ActionGroup { Name = "分组", Actions = [child] };
        var root = new DelayAction { Name = "根动作", DurationMs = 200 };
        var viewModel = CreateViewModel(CreatePreset(group, root));
        var groupItem = viewModel.Actions[0];
        var childItem = groupItem.Children[0];
        var rootItem = viewModel.Actions[1];

        Assert.IsTrue(viewModel.UpdateDragPreview(childItem, rootItem));
        Assert.IsTrue(childItem.IsDragging);
        Assert.AreEqual(DropPreviewKind.Before, rootItem.DropPreview);
        Assert.AreEqual(DropPreviewKind.None, groupItem.DropPreview);

        Assert.IsTrue(viewModel.UpdateDragPreview(rootItem, groupItem));
        Assert.AreEqual(DropPreviewKind.Inside, groupItem.DropPreview);

        Assert.IsTrue(viewModel.UpdateDragPreview(childItem, target: null));
        Assert.IsTrue(viewModel.ShowsRootDropPreview);

        viewModel.ClearDragPreview();

        Assert.IsFalse(childItem.IsDragging);
        Assert.IsFalse(rootItem.IsDragging);
        Assert.IsFalse(viewModel.ShowsRootDropPreview);
        Assert.AreEqual(DropPreviewKind.None, groupItem.DropPreview);
    }

    [TestMethod]
    public void ValidationError_MarksInvalidActionAndItsGroup()
    {
        var invalidChild = new DelayAction { Name = "错误等待", DurationMs = -1 };
        var group = new ActionGroup { Name = "动作组", Actions = [invalidChild] };

        var viewModel = CreateViewModel(CreatePreset(group));

        Assert.IsTrue(viewModel.Actions[0].HasValidationError);
        Assert.IsTrue(viewModel.Actions[0].Children[0].HasValidationError);
    }

    private static ActionEditorViewModel CreateViewModel(AutomationPreset preset)
    {
        return new ActionEditorViewModel(
            new ResourceLocalizationService("zh-CN"),
            preset);
    }

    private static AutomationPreset CreatePreset(params AutomationAction[] actions)
    {
        return new AutomationPreset
        {
            Name = "测试预设",
            Actions = [.. actions]
        };
    }

    private static TargetPosition CreateTarget()
    {
        return new TargetPosition
        {
            MonitorDeviceName = "DISPLAY1",
            X = 10,
            Y = 10,
            RecordedWidth = 1920,
            RecordedHeight = 1080,
            DpiX = 96,
            DpiY = 96
        };
    }
}

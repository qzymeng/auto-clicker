using AutoFlow.App.Presets;
using AutoFlow.App.Recording;
using AutoFlow.App.Editor;
using AutoFlow.App.Execution;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Displays;
using AutoFlow.Infrastructure.Localization;
using AutoFlow.Core.Execution;

namespace AutoFlow.Tests;

[TestClass]
public sealed class PresetWorkspaceViewModelTests
{
    [TestMethod]
    public async Task StartExecutionAsync_WhileRunning_DisablesEditingAndShowsUnsavedNotice()
    {
        var repository = new InMemoryPresetRepository();
        var interaction = new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("执行测试", null)
        };
        var execution = new FakeExecutionWorkflowService();
        var workspace = CreateWorkspace(repository, interaction, executionWorkflowService: execution);
        await workspace.CreateNewAsync();

        var running = workspace.StartExecutionAsync();
        await AsyncTest.WaitUntilAsync(() => execution.IsActive);

        Assert.IsFalse(workspace.CanEditPreset);
        Assert.IsTrue(workspace.CanPauseExecution);
        Assert.AreEqual("正在执行当前未保存版本。", workspace.ExecutionNotice);

        execution.Complete();
        await running;
        Assert.IsTrue(workspace.CanEditPreset);
        Assert.AreEqual("任务执行完成。", workspace.ExecutionNotice);
    }

    [TestMethod]
    public async Task RecordCurrentAsync_DelegatesToWorkflowAndKeepsEditorDirty()
    {
        var repository = new InMemoryPresetRepository();
        var interaction = new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("录制测试", null)
        };
        var workflow = new FakeRecordingWorkflowService();
        var workspace = CreateWorkspace(repository, interaction, workflow);
        await workspace.CreateNewAsync();

        await workspace.RecordCurrentAsync();

        Assert.AreEqual(1, workflow.CallCount);
        Assert.HasCount(1, workspace.Editor!.Actions);
        Assert.IsTrue(workspace.IsEditorDirty);
    }

    [TestMethod]
    public async Task CreateNewAsync_WithValidInput_OpensDirtyEmptyEditor()
    {
        var repository = new InMemoryPresetRepository();
        var interaction = new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("自动签到", "工作日使用")
        };
        var workspace = CreateWorkspace(repository, interaction);

        await workspace.CreateNewAsync();

        Assert.IsTrue(workspace.IsEditing);
        Assert.IsNotNull(workspace.Editor);
        Assert.IsTrue(workspace.Editor.IsDirty);
        Assert.AreEqual("自动签到", workspace.Editor.PresetName);
        Assert.AreEqual("工作日使用", workspace.Editor.PresetDescription);
        Assert.IsEmpty(workspace.Editor.Actions);
        Assert.AreEqual(0, repository.SaveCount);
    }

    [TestMethod]
    public async Task SaveCurrentAsync_WhenPresetIsValid_PersistsAndClearsDirtyState()
    {
        var repository = new InMemoryPresetRepository();
        var interaction = new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("保存测试", null)
        };
        var workspace = CreateWorkspace(repository, interaction);
        await workspace.CreateNewAsync();

        var saved = await workspace.SaveCurrentAsync();

        Assert.IsTrue(saved);
        Assert.AreEqual(1, repository.SaveCount);
        Assert.IsFalse(workspace.Editor?.IsDirty);
        Assert.HasCount(1, workspace.Presets);
        Assert.IsEmpty(interaction.Errors);
    }

    [TestMethod]
    public async Task TryLeaveEditorAsync_WhenDirty_HonorsCancelDiscardAndSave()
    {
        var cancelRepository = new InMemoryPresetRepository();
        var cancelInteraction = CreateInteractionWithNewPreset(UnsavedChangesChoice.Cancel);
        var cancelWorkspace = CreateWorkspace(cancelRepository, cancelInteraction);
        await cancelWorkspace.CreateNewAsync();

        Assert.IsFalse(await cancelWorkspace.TryLeaveEditorAsync());
        Assert.IsTrue(cancelWorkspace.IsEditing);
        Assert.AreEqual(0, cancelRepository.SaveCount);

        var discardRepository = new InMemoryPresetRepository();
        var discardInteraction = CreateInteractionWithNewPreset(UnsavedChangesChoice.Discard);
        var discardWorkspace = CreateWorkspace(discardRepository, discardInteraction);
        await discardWorkspace.CreateNewAsync();

        Assert.IsTrue(await discardWorkspace.TryLeaveEditorAsync());
        Assert.IsFalse(discardWorkspace.IsEditing);
        Assert.AreEqual(0, discardRepository.SaveCount);

        var saveRepository = new InMemoryPresetRepository();
        var saveInteraction = CreateInteractionWithNewPreset(UnsavedChangesChoice.Save);
        var saveWorkspace = CreateWorkspace(saveRepository, saveInteraction);
        await saveWorkspace.CreateNewAsync();

        Assert.IsTrue(await saveWorkspace.TryLeaveEditorAsync());
        Assert.IsFalse(saveWorkspace.IsEditing);
        Assert.AreEqual(1, saveRepository.SaveCount);
    }

    [TestMethod]
    public async Task ImportAsync_WhenIdConflicts_UsesSelectedConflictResolution()
    {
        var existing = CreatePreset("本地预设");
        var imported = new AutomationPreset
        {
            Id = existing.Id,
            Name = "导入预设",
            CreatedAtUtc = existing.CreatedAtUtc,
            UpdatedAtUtc = existing.UpdatedAtUtc
        };
        var repository = new InMemoryPresetRepository(existing)
        {
            ExternalPreset = imported
        };
        var interaction = new FakePresetInteractionService
        {
            ImportPath = "incoming.autoflow",
            ConflictResolution = PresetImportConflictResolution.CreateCopy
        };
        var workspace = CreateWorkspace(repository, interaction);

        await workspace.ImportAsync();

        Assert.AreEqual(PresetImportConflictResolution.CreateCopy, repository.LastImportResolution);
        Assert.AreEqual(1, interaction.ConflictPromptCount);
    }

    [TestMethod]
    public async Task ExportCurrentAsync_WhenDirty_SavesBeforeExporting()
    {
        var repository = new InMemoryPresetRepository();
        var interaction = new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("导出预设", null),
            ExportPath = "export.autoflow"
        };
        var workspace = CreateWorkspace(repository, interaction);
        await workspace.CreateNewAsync();

        await workspace.ExportCurrentAsync();

        Assert.AreEqual(1, repository.SaveCount);
        Assert.AreEqual(1, repository.ExportCount);
        Assert.AreEqual("export.autoflow", repository.LastExportPath);
        Assert.IsFalse(workspace.Editor?.IsDirty);
    }

    private static PresetWorkspaceViewModel CreateWorkspace(
        InMemoryPresetRepository repository,
        FakePresetInteractionService interaction,
        IRecordingWorkflowService? recordingWorkflowService = null,
        IExecutionWorkflowService? executionWorkflowService = null)
    {
        return new PresetWorkspaceViewModel(
            repository,
            new ResourceLocalizationService("zh-CN"),
            interaction,
            timeProvider: new FixedTimeProvider(
                new DateTimeOffset(2026, 7, 18, 12, 0, 0, TimeSpan.Zero)),
            recordingWorkflowService: recordingWorkflowService,
            executionWorkflowService: executionWorkflowService);
    }

    private static FakePresetInteractionService CreateInteractionWithNewPreset(
        UnsavedChangesChoice choice)
    {
        return new FakePresetInteractionService
        {
            NewPresetInput = new NewPresetInput("未保存预设", null),
            UnsavedChoice = choice
        };
    }

    private static AutomationPreset CreatePreset(string name)
    {
        var now = new DateTimeOffset(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);
        return new AutomationPreset
        {
            Name = name,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeRecordingWorkflowService : IRecordingWorkflowService
    {
        public int CallCount { get; private set; }

        public Task RecordAsync(
            ActionEditorViewModel editor,
            Func<Task<bool>> saveBeforeElevationAsync)
        {
            CallCount++;
            editor.AppendRecordedActions(
            [
                new DelayAction
                {
                    Name = "录制等待 1",
                    Source = ActionSource.Recording,
                    DurationMs = 100
                }
            ]);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeExecutionWorkflowService : IExecutionWorkflowService
    {
        private readonly TaskCompletionSource<ExecutionResult> _completion = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public event EventHandler<ExecutionSnapshot>? SnapshotChanged;

        public ExecutionSnapshot Snapshot { get; private set; } = new(
            null, ExecutionState.Idle, 0, 1, 0, null, TimeSpan.Zero);

        public bool IsActive => Snapshot.State == ExecutionState.Running;

        public IReadOnlyList<DisplayMonitorSnapshot> GetAvailableMonitors() =>
            [new("DISPLAY", 0, 0, 1920, 1080, 96, 96)];

        public Task<ExecutionResult> StartAsync(
            AutomationPreset preset,
            bool confirmInfiniteGroupRisk,
            bool isUnsavedVersion = false,
            CancellationToken cancellationToken = default)
        {
            Snapshot = new ExecutionSnapshot(
                Guid.NewGuid(), ExecutionState.Running, 1, 1, 1, "测试动作", TimeSpan.Zero);
            SnapshotChanged?.Invoke(this, Snapshot);
            return _completion.Task;
        }

        public void Complete()
        {
            Snapshot = Snapshot with { State = ExecutionState.Completed };
            SnapshotChanged?.Invoke(this, Snapshot);
            _completion.TrySetResult(new ExecutionResult(
                Snapshot.ExecutionId!.Value,
                ExecutionState.Completed,
                false,
                1,
                0,
                TimeSpan.Zero));
        }

        public void Pause() { }

        public void Resume() { }

        public void Step() { }

        public Task StopAsync() => Task.CompletedTask;
    }

    private sealed class FakePresetInteractionService : IPresetInteractionService
    {
        public NewPresetInput? NewPresetInput { get; set; }

        public UnsavedChangesChoice UnsavedChoice { get; set; }

        public string? ImportPath { get; set; }

        public string? ExportPath { get; set; }

        public PresetImportConflictResolution ConflictResolution { get; set; }

        public int ConflictPromptCount { get; private set; }

        public List<string> Errors { get; } = [];

        public NewPresetInput? RequestNewPreset() => NewPresetInput;

        public UnsavedChangesChoice ConfirmUnsavedChanges(string presetName) => UnsavedChoice;

        public string? SelectImportFile() => ImportPath;

        public string? SelectExportFile(string suggestedFileName) => ExportPath;

        public PresetImportConflictResolution ConfirmImportConflict(string presetName)
        {
            ConflictPromptCount++;
            return ConflictResolution;
        }

        public bool ConfirmInfiniteExecutionRisk() => true;

        public bool ConfirmMonitorNotFound(string monitorName) => true;

        public bool ConfirmDeletePreset(string presetName) => true;

        public void ShowError(string message)
        {
            Errors.Add(message);
        }

        public void ShowInformation(string message)
        {
        }
    }

    private sealed class InMemoryPresetRepository : IPresetRepository
    {
        private readonly Dictionary<Guid, AutomationPreset> _presets = [];

        public InMemoryPresetRepository(params AutomationPreset[] presets)
        {
            foreach (var preset in presets)
            {
                _presets[preset.Id] = preset;
            }
        }

        public string PresetsDirectory => "memory";

        public int SaveCount { get; private set; }

        public int ExportCount { get; private set; }

        public string? LastExportPath { get; private set; }

        public PresetImportConflictResolution? LastImportResolution { get; private set; }

        public AutomationPreset? ExternalPreset { get; set; }

        public Task<PresetCatalogResult> ListAsync(CancellationToken cancellationToken = default)
        {
            var summaries = _presets.Values
                .Select(preset => new PresetSummary(
                    preset.Id,
                    preset.Name,
                    preset.Description,
                    preset.Category,
                    preset.CreatedAtUtc,
                    preset.UpdatedAtUtc))
                .ToArray();
            return Task.FromResult(new PresetCatalogResult(summaries, []));
        }

        public Task<AutomationPreset> LoadAsync(
            Guid presetId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_presets[presetId]);
        }

        public Task SaveAsync(
            AutomationPreset preset,
            CancellationToken cancellationToken = default)
        {
            SaveCount++;
            _presets[preset.Id] = preset;
            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(
            Guid presetId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_presets.ContainsKey(presetId));
        }

        public Task<AutomationPreset> ReadExternalAsync(
            string sourcePath,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ExternalPreset!);
        }

        public Task<PresetImportResult> ImportAsync(
            AutomationPreset preset,
            PresetImportConflictResolution conflictResolution,
            CancellationToken cancellationToken = default)
        {
            LastImportResolution = conflictResolution;
            var imported = preset;
            var outcome = PresetImportOutcome.Imported;

            if (_presets.ContainsKey(preset.Id))
            {
                if (conflictResolution == PresetImportConflictResolution.Cancel)
                {
                    return Task.FromResult(
                        new PresetImportResult(PresetImportOutcome.Cancelled, null));
                }

                if (conflictResolution == PresetImportConflictResolution.CreateCopy)
                {
                    imported = CreatePreset(preset.Name);
                    outcome = PresetImportOutcome.CreatedCopy;
                }
                else
                {
                    outcome = PresetImportOutcome.Replaced;
                }
            }

            _presets[imported.Id] = imported;
            return Task.FromResult(new PresetImportResult(outcome, imported));
        }

        public Task ExportAsync(
            AutomationPreset preset,
            string destinationPath,
            CancellationToken cancellationToken = default)
        {
            ExportCount++;
            LastExportPath = destinationPath;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(
            Guid presetId,
            CancellationToken cancellationToken = default)
        {
            _presets.Remove(presetId);
            return Task.CompletedTask;
        }
    }
}

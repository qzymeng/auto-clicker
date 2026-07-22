using System.Text.Json.Nodes;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Presets;
using AutoFlow.Core.Input;
using AutoFlow.Storage.Presets;

namespace AutoFlow.Tests;

[TestClass]
public sealed class JsonPresetRepositoryTests
{
    private static readonly DateTimeOffset InitialTime =
        new(2026, 7, 18, 8, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task SaveAsync_ThenLoadAsync_PreservesCompletePresetAndSchema()
    {
        var directory = CreateTestDirectory();

        try
        {
            var timeProvider = new FixedTimeProvider(InitialTime.AddHours(1));
            var repository = new JsonPresetRepository(directory, "1.2.3", timeProvider);
            var preset = CreateCompletePreset();

            await repository.SaveAsync(preset);
            var loaded = await repository.LoadAsync(preset.Id);
            var json = await File.ReadAllTextAsync(repository.GetPresetPath(preset.Id));

            Assert.Contains("\"schemaVersion\": 4", json);
            Assert.Contains("\"applicationVersion\": \"1.2.3\"", json);
            Assert.Contains("\"kind\": \"mouse\"", json);
            Assert.Contains("\"kind\": \"group\"", json);
            Assert.AreEqual(InitialTime.AddHours(1), preset.UpdatedAtUtc);
            Assert.AreEqual(preset.Id, loaded.Id);
            Assert.AreEqual("完整预设", loaded.Name);
            Assert.AreEqual("说明", loaded.Description);
            Assert.AreEqual(LoopMode.FixedCount, loaded.Loop.Mode);
            Assert.AreEqual(3, loaded.Loop.Count);
            Assert.HasCount(5, loaded.Actions);

            var mouse = Assert.IsInstanceOfType<MouseAction>(loaded.Actions[0]);
            Assert.AreEqual(MouseOperation.Drag, mouse.Operation);
            Assert.AreEqual(AutomationMouseButton.XButton2, mouse.Button);
            Assert.AreEqual(2, mouse.ClickCount);
            Assert.AreEqual(450, mouse.DragDurationMs);
            Assert.AreEqual("DISPLAY2", mouse.Target?.MonitorDeviceName);
            Assert.AreEqual(300, mouse.EndTarget?.X);
            Assert.AreEqual(WaitMode.Random, mouse.BeforeWait.Mode);
            Assert.AreEqual(FailureMode.Retry, mouse.FailurePolicy.Mode);

            var keyboard = Assert.IsInstanceOfType<KeyboardAction>(loaded.Actions[1]);
            Assert.AreEqual(KeyboardOperation.KeyUp, keyboard.Operation);
            Assert.AreEqual(VirtualKey.RightControl, keyboard.Key);
            Assert.AreEqual(321, keyboard.BeforeWait.OriginalDurationMs);

            var text = Assert.IsInstanceOfType<TextInputAction>(loaded.Actions[2]);
            Assert.AreEqual("第一行\n第二行", text.Text);

            var delay = Assert.IsInstanceOfType<DelayAction>(loaded.Actions[3]);
            Assert.AreEqual(750, delay.DurationMs);

            var group = Assert.IsInstanceOfType<ActionGroup>(loaded.Actions[4]);
            Assert.AreEqual(LoopMode.Duration, group.Loop.Mode);
            Assert.HasCount(1, group.Actions);
            Assert.IsInstanceOfType<DelayAction>(group.Actions[0]);
            Assert.IsEmpty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task SaveAsync_ThenLoadAsync_PreservesWindowTargetAndDisplayEnvironment()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            preset.TargetMode = TargetMode.WindowPresent;
            preset.WindowTarget = new WindowTargetDefinition
            {
                ProcessName = "notepad",
                ExecutablePath = @"C:\Windows\System32\notepad.exe",
                WindowClassName = "Notepad",
                WindowTitle = "测试文档",
                TitleMatchMode = WindowTitleMatchMode.Contains
            };
            preset.DisplayEnvironment.Monitors.Add(new RecordedDisplayMonitor
            {
                DeviceName = @"\\.\DISPLAY2",
                Left = -2560,
                Top = 0,
                Width = 2560,
                Height = 1440,
                DpiX = 144,
                DpiY = 144
            });

            await repository.SaveAsync(preset);
            var loaded = await repository.LoadAsync(preset.Id);

            Assert.AreEqual(TargetMode.WindowPresent, loaded.TargetMode);
            Assert.AreEqual("notepad", loaded.WindowTarget?.ProcessName);
            Assert.AreEqual(WindowTitleMatchMode.Contains, loaded.WindowTarget?.TitleMatchMode);
            Assert.HasCount(1, loaded.DisplayEnvironment.Monitors);
            Assert.AreEqual(-2560, loaded.DisplayEnvironment.Monitors[0].Left);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task SaveAsync_ThenLoadAsync_PreservesIgnoredWindowTitleMatchMode()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            preset.TargetMode = TargetMode.WindowPresent;
            preset.WindowTarget = new WindowTargetDefinition
            {
                ProcessName = "notepad",
                WindowClassName = "Notepad",
                WindowTitle = "未保存 - 记事本",
                TitleMatchMode = WindowTitleMatchMode.Ignore
            };

            await repository.SaveAsync(preset);
            var loaded = await repository.LoadAsync(preset.Id);

            Assert.AreEqual(WindowTitleMatchMode.Ignore, loaded.WindowTarget?.TitleMatchMode);
            Assert.AreEqual("未保存 - 记事本", loaded.WindowTarget?.WindowTitle);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WithSchemaThree_PreservesConfiguredTitleMatchMode()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            preset.TargetMode = TargetMode.WindowPresent;
            preset.WindowTarget = new WindowTargetDefinition
            {
                ProcessName = "notepad",
                WindowTitle = "工作记录",
                TitleMatchMode = WindowTitleMatchMode.Contains
            };
            await repository.SaveAsync(preset);
            var source = JsonNode.Parse(
                await File.ReadAllTextAsync(repository.GetPresetPath(preset.Id)))!;
            source["schemaVersion"] = 3;
            var path = Path.Combine(directory, "schema-three.autoflow");
            await File.WriteAllTextAsync(path, source.ToJsonString());

            var migrated = await repository.ReadExternalAsync(path);

            Assert.AreEqual(WindowTitleMatchMode.Contains, migrated.WindowTarget?.TitleMatchMode);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_WithSchemaThree_PersistsMigrationForInternalPreset()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            await repository.SaveAsync(preset);
            var path = repository.GetPresetPath(preset.Id);
            var source = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            source["schemaVersion"] = 3;
            await File.WriteAllTextAsync(path, source.ToJsonString());

            _ = await repository.LoadAsync(preset.Id);

            var migrated = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            Assert.AreEqual(4, migrated["schemaVersion"]!.GetValue<int>());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WithSchemaTwo_MigratesToGlobalMonitorCoordinates()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            await repository.SaveAsync(preset);
            var source = JsonNode.Parse(
                await File.ReadAllTextAsync(repository.GetPresetPath(preset.Id)))!;
            source["schemaVersion"] = 2;
            source.AsObject().Remove("targetMode");
            source.AsObject().Remove("windowTarget");
            source.AsObject().Remove("displayEnvironment");
            RemovePropertyRecursively(source, "coordinateSpace");
            var path = Path.Combine(directory, "schema-two.autoflow");
            await File.WriteAllTextAsync(path, source.ToJsonString());

            var migrated = await repository.ReadExternalAsync(path);

            Assert.AreEqual(TargetMode.GlobalScreen, migrated.TargetMode);
            Assert.IsNull(migrated.WindowTarget);
            Assert.IsEmpty(migrated.DisplayEnvironment.Monitors);
            var mouse = Assert.IsInstanceOfType<MouseAction>(migrated.Actions[0]);
            Assert.AreEqual(CoordinateSpace.Monitor, mouse.Target?.CoordinateSpace);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WithSchemaOne_MigratesOriginalWaitsRecursively()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            await repository.SaveAsync(preset);
            var sourcePath = repository.GetPresetPath(preset.Id);
            var legacy = JsonNode.Parse(await File.ReadAllTextAsync(sourcePath))!;
            legacy["schemaVersion"] = 1;
            RemovePropertyRecursively(legacy, "originalDurationMs");
            var legacyPath = Path.Combine(directory, "schema-one.autoflow");
            await File.WriteAllTextAsync(legacyPath, legacy.ToJsonString());

            var migrated = await repository.ReadExternalAsync(legacyPath);

            var keyboard = Assert.IsInstanceOfType<KeyboardAction>(migrated.Actions[1]);
            Assert.AreEqual(321, keyboard.BeforeWait.DurationMs);
            Assert.AreEqual(321, keyboard.BeforeWait.OriginalDurationMs);
            var group = Assert.IsInstanceOfType<ActionGroup>(migrated.Actions[4]);
            Assert.AreEqual(45, group.Actions[0].BeforeWait.OriginalDurationMs);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ListAsync_WhenOneFileIsDamaged_ReturnsValidPresetAndIssue()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            await repository.SaveAsync(preset);
            var damagedPath = Path.Combine(directory, "damaged.autoflow");
            await File.WriteAllTextAsync(damagedPath, "{ invalid json");

            var catalog = await repository.ListAsync();

            Assert.HasCount(1, catalog.Presets);
            Assert.AreEqual(preset.Id, catalog.Presets[0].Id);
            Assert.HasCount(1, catalog.Issues);
            Assert.AreEqual(damagedPath, catalog.Issues[0].FilePath);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WhenSchemaIsNewer_RejectsFileWithoutChangingIt()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var externalPath = Path.Combine(directory, "future.autoflow");
            const string json = """
                {
                  "schemaVersion": 99,
                  "applicationVersion": "99.0",
                  "id": "b9e08825-730b-40b4-b75c-87371ca2d89b",
                  "name": "未来预设"
                }
                """;
            await File.WriteAllTextAsync(externalPath, json);

            var exception = await Assert.ThrowsAsync<PresetFileException>(
                () => repository.ReadExternalAsync(externalPath));

            Assert.Contains("99", exception.Message);
            Assert.AreEqual(json, await File.ReadAllTextAsync(externalPath));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WithContinuousMigration_UpgradesBeforeDeserialization()
    {
        var directory = CreateTestDirectory();

        try
        {
            var externalPath = Path.Combine(directory, "legacy.autoflow");
            var id = Guid.NewGuid();
            await File.WriteAllTextAsync(
                externalPath,
                $$"""
                {
                  "schemaVersion": 0,
                  "applicationVersion": "0.9.0",
                  "id": "{{id}}",
                  "legacyName": "旧预设",
                  "description": "",
                  "createdAt": "2026-07-18T08:00:00+00:00",
                  "updatedAt": "2026-07-18T08:00:00+00:00",
                  "loop": { "mode": "Once", "count": 1, "durationMs": 0 },
                  "actions": []
                }
                """);
            var repository = new JsonPresetRepository(
                directory,
                "1.0.0",
                migrations: [new SchemaZeroToOneMigration()]);

            var preset = await repository.ReadExternalAsync(externalPath);

            Assert.AreEqual(id, preset.Id);
            Assert.AreEqual("旧预设", preset.Name);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ReadExternalAsync_WhenMigrationIsMissing_RejectsLegacyFile()
    {
        var directory = CreateTestDirectory();

        try
        {
            var path = Path.Combine(directory, "legacy.autoflow");
            await File.WriteAllTextAsync(path, "{ \"schemaVersion\": 0 }");
            var repository = new JsonPresetRepository(directory, "1.0.0");

            var exception = await Assert.ThrowsAsync<PresetFileException>(
                () => repository.ReadExternalAsync(path));

            Assert.Contains("迁移", exception.Message);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ImportAsync_WhenIdConflicts_CanCancelReplaceOrCreateCopy()
    {
        var directory = CreateTestDirectory();

        try
        {
            var timeProvider = new FixedTimeProvider(InitialTime.AddDays(1));
            var repository = new JsonPresetRepository(directory, "1.0.0", timeProvider);
            var existing = CreateCompletePreset();
            await repository.SaveAsync(existing);
            var imported = CreateCompletePreset(existing.Id, "导入版本");

            var cancelled = await repository.ImportAsync(
                imported,
                PresetImportConflictResolution.Cancel);
            Assert.AreEqual(PresetImportOutcome.Cancelled, cancelled.Outcome);
            Assert.AreEqual("完整预设", (await repository.LoadAsync(existing.Id)).Name);

            var replaced = await repository.ImportAsync(
                imported,
                PresetImportConflictResolution.Replace);
            Assert.AreEqual(PresetImportOutcome.Replaced, replaced.Outcome);
            Assert.AreEqual("导入版本", (await repository.LoadAsync(existing.Id)).Name);

            var copied = await repository.ImportAsync(
                imported,
                PresetImportConflictResolution.CreateCopy);
            Assert.AreEqual(PresetImportOutcome.CreatedCopy, copied.Outcome);
            Assert.IsNotNull(copied.Preset);
            Assert.AreNotEqual(existing.Id, copied.Preset.Id);
            Assert.AreEqual(InitialTime.AddDays(1), copied.Preset.CreatedAtUtc);
            Assert.IsTrue(await repository.ExistsAsync(copied.Preset.Id));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ImportAsync_WhenIdDoesNotConflict_AddsPresetWithoutConflictPromptResolution()
    {
        var directory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var imported = CreateCompletePreset();

            var result = await repository.ImportAsync(
                imported,
                PresetImportConflictResolution.Cancel);

            Assert.AreEqual(PresetImportOutcome.Imported, result.Outcome);
            Assert.AreSame(imported, result.Preset);
            Assert.IsTrue(await repository.ExistsAsync(imported.Id));
            Assert.AreEqual(imported.Name, (await repository.LoadAsync(imported.Id)).Name);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task ExportAsync_ThenReadExternalAsync_PreservesSavedPreset()
    {
        var directory = CreateTestDirectory();
        var exportDirectory = CreateTestDirectory();

        try
        {
            var repository = new JsonPresetRepository(directory, "1.0.0");
            var preset = CreateCompletePreset();
            await repository.SaveAsync(preset);
            var exportPath = Path.Combine(exportDirectory, "我的预设.autoflow");

            await repository.ExportAsync(preset, exportPath);
            var exported = await repository.ReadExternalAsync(exportPath);

            Assert.AreEqual(preset.Id, exported.Id);
            Assert.AreEqual(preset.Name, exported.Name);
            Assert.IsTrue(File.Exists(exportPath));
            Assert.IsEmpty(Directory.GetFiles(exportDirectory, "*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
            Directory.Delete(exportDirectory, recursive: true);
        }
    }

    private static AutomationPreset CreateCompletePreset(
        Guid? id = null,
        string name = "完整预设")
    {
        return new AutomationPreset
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            Description = "说明",
            CreatedAtUtc = InitialTime,
            UpdatedAtUtc = InitialTime.AddMinutes(30),
            Loop = new LoopConfiguration { Mode = LoopMode.FixedCount, Count = 3 },
            Actions =
            [
                new MouseAction
                {
                    Name = "拖拽",
                    Operation = MouseOperation.Drag,
                    Button = AutomationMouseButton.XButton2,
                    ClickCount = 2,
                    DragDurationMs = 450,
                    Target = CreateTarget("DISPLAY2", 100, 200),
                    EndTarget = CreateTarget("DISPLAY2", 300, 400),
                    BeforeWait = new WaitConfiguration
                    {
                        Mode = WaitMode.Random,
                        MinimumMs = 50,
                        MaximumMs = 100
                    },
                    FailurePolicy = new FailurePolicy
                    {
                        Mode = FailureMode.Retry,
                        MaximumRetries = 3,
                        RetryIntervalMs = 250,
                        AfterRetryFailure = RetryFailureBehavior.SkipAction
                    }
                },
                new KeyboardAction
                {
                    Name = "松开右 Ctrl",
                    Operation = KeyboardOperation.KeyUp,
                    Key = VirtualKey.RightControl,
                    BeforeWait = new WaitConfiguration
                    {
                        Mode = WaitMode.Fixed,
                        OriginalDurationMs = 321,
                        DurationMs = 321
                    }
                },
                new TextInputAction { Name = "文本", Text = "第一行\n第二行" },
                new DelayAction { Name = "等待", DurationMs = 750 },
                new ActionGroup
                {
                    Name = "分组",
                    Loop = new LoopConfiguration { Mode = LoopMode.Duration, DurationMs = 2_000 },
                    Actions =
                    [
                        new DelayAction
                        {
                            Name = "组内等待",
                            DurationMs = 100,
                            BeforeWait = new WaitConfiguration
                            {
                                Mode = WaitMode.Fixed,
                                OriginalDurationMs = 45,
                                DurationMs = 45
                            }
                        }
                    ]
                }
            ]
        };
    }

    private static TargetPosition CreateTarget(string monitor, int x, int y)
    {
        return new TargetPosition
        {
            MonitorDeviceName = monitor,
            X = x,
            Y = y,
            RecordedWidth = 2560,
            RecordedHeight = 1440,
            DpiX = 144,
            DpiY = 144
        };
    }

    private static string CreateTestDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "AutoFlow.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void RemovePropertyRecursively(JsonNode node, string propertyName)
    {
        if (node is JsonObject jsonObject)
        {
            jsonObject.Remove(propertyName);

            foreach (var child in jsonObject.Select(property => property.Value).OfType<JsonNode>())
            {
                RemovePropertyRecursively(child, propertyName);
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var child in jsonArray.OfType<JsonNode>())
            {
                RemovePropertyRecursively(child, propertyName);
            }
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class SchemaZeroToOneMigration : IPresetMigration
    {
        public int FromVersion => 0;

        public int ToVersion => 1;

        public JsonNode Migrate(JsonNode source)
        {
            var result = source.DeepClone();
            result["schemaVersion"] = 1;
            result["name"] = result["legacyName"]?.GetValue<string>();
            result.AsObject().Remove("legacyName");
            return result;
        }
    }
}

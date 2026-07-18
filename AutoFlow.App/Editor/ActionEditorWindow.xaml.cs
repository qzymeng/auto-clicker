using System.Windows;
using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Input;
using AutoFlow.Core.Localization;
using AutoFlow.Windows.Displays;
using AutomationMouseAction = AutoFlow.Core.Automation.Models.MouseAction;

namespace AutoFlow.App.Editor;

public partial class ActionEditorWindow : Window
{
    public ActionEditorWindow(ILocalizationService localizationService)
    {
        ArgumentNullException.ThrowIfNull(localizationService);

        InitializeComponent();
        var coordinatePickerService = new OverlayCoordinatePickerService(
            this,
            new DisplayMonitorService(),
            localizationService,
            new NativeWindowBoundsService());
        DataContext = new ActionEditorViewModel(
            localizationService,
            CreateDiagnosticPreset(localizationService),
            coordinatePickerService);
    }

    private static AutomationPreset CreateDiagnosticPreset(
        ILocalizationService localizationService)
    {
        string Numbered(string resourceKey)
        {
            return $"{localizationService.GetString(resourceKey)} 1";
        }

        return new AutomationPreset
        {
            Name = localizationService.GetString("EditorDiagnosticPresetName"),
            Description = localizationService.GetString("EditorDiagnosticPresetDescription"),
            Actions =
            [
                new AutomationMouseAction
                {
                    Name = Numbered("EditorDefaultMouseActionName"),
                    Operation = MouseOperation.Click,
                    Button = AutomationMouseButton.Left,
                    Target = MouseActionEditorItemViewModel.CreateDefaultTarget()
                },
                new DelayAction
                {
                    Name = Numbered("EditorDefaultDelayActionName"),
                    DurationMs = 500
                },
                new ActionGroup
                {
                    Name = Numbered("EditorDefaultGroupName"),
                    Actions =
                    [
                        new KeyboardAction
                        {
                            Name = Numbered("EditorDefaultKeyboardActionName"),
                            Operation = KeyboardOperation.KeyDown,
                            Key = VirtualKey.Enter
                        },
                        new TextInputAction
                        {
                            Name = Numbered("EditorDefaultTextActionName"),
                            Text = localizationService.GetString("EditorDefaultTextContent")
                        }
                    ]
                }
            ]
        };
    }
}

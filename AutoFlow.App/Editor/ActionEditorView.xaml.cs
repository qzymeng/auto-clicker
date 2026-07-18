using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace AutoFlow.App.Editor;

public partial class ActionEditorView : UserControl
{
    private Point _dragStart;
    private ActionEditorItemViewModel? _draggedItem;

    public ActionEditorView()
    {
        InitializeComponent();
    }

    private void OnActionTreePreviewMouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(ActionTree);
        _draggedItem = GetItemFromOriginalSource(e.OriginalSource);
    }

    private void OnActionTreePreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _draggedItem is null)
        {
            return;
        }

        var current = e.GetPosition(ActionTree);

        if (Math.Abs(current.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var draggedItem = _draggedItem;
        var data = new DataObject(typeof(ActionEditorItemViewModel), draggedItem);

        try
        {
            DragDrop.DoDragDrop(ActionTree, data, DragDropEffects.Move);
        }
        finally
        {
            if (DataContext is ActionEditorViewModel viewModel)
            {
                viewModel.ClearDragPreview();
            }

            _draggedItem = null;
        }
    }

    private void OnActionTreeDragOver(object sender, DragEventArgs e)
    {
        var source = e.Data.GetData(typeof(ActionEditorItemViewModel))
            as ActionEditorItemViewModel;
        var target = GetItemFromOriginalSource(e.OriginalSource);
        var canDrop = DataContext is ActionEditorViewModel viewModel &&
            source is not null &&
            viewModel.UpdateDragPreview(source, target);

        e.Effects = canDrop
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnActionTreeDrop(object sender, DragEventArgs e)
    {
        if (DataContext is not ActionEditorViewModel viewModel ||
            e.Data.GetData(typeof(ActionEditorItemViewModel)) is not ActionEditorItemViewModel source)
        {
            return;
        }

        var target = GetItemFromOriginalSource(e.OriginalSource);

        try
        {
            if (!viewModel.CanMoveAction(source, target))
            {
                return;
            }

            if (target is null)
            {
                viewModel.MoveActionToRootEnd(source);
            }
            else
            {
                viewModel.MoveAction(source, target);
            }

            e.Handled = true;
        }
        finally
        {
            viewModel.ClearDragPreview();
        }
    }

    private ActionEditorItemViewModel? GetItemFromOriginalSource(object originalSource)
    {
        var current = originalSource as DependencyObject;

        while (current is not null)
        {
            if (current is TreeViewItem treeViewItem)
            {
                return treeViewItem.DataContext as ActionEditorItemViewModel;
            }

            current = GetParent(current);
        }

        return null;
    }

    private static DependencyObject? GetParent(DependencyObject current)
    {
        if (current is Visual or Visual3D)
        {
            return VisualTreeHelper.GetParent(current);
        }

        if (current is FrameworkContentElement frameworkContentElement)
        {
            return frameworkContentElement.Parent;
        }

        if (current is ContentElement contentElement)
        {
            return ContentOperations.GetParent(contentElement);
        }

        return LogicalTreeHelper.GetParent(current);
    }

}

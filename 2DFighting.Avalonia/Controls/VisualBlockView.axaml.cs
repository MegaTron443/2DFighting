using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using TwoDFighting.Avalonia.ViewModels;
using TwoDFighting.Avalonia.Views;

namespace TwoDFighting.Avalonia.Controls;

public partial class VisualBlockView : UserControl
{
    public VisualBlockView()
    {
        InitializeComponent();
    }

    private CharacterEditorViewModel? FindRootViewModel()
    {
        Window? win = this.FindAncestorOfType<Window>();
        return win?.DataContext as CharacterEditorViewModel;
    }

    private void OnSelectBlockClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is VisualBlockNodeViewModel node)
        {
            CharacterEditorViewModel? root = FindRootViewModel();
            if (root != null)
            {
                root.SelectedBlock = node;
            }
        }
    }

    private void OnFieldGotFocus(object? sender, GotFocusEventArgs e)
    {
        if (sender is Control ctl && ctl.DataContext is BlockFieldItem field)
        {
            CharacterEditorViewModel? root = FindRootViewModel();
            if (root != null)
            {
                root.ActiveField = field;
            }
        }
    }
}

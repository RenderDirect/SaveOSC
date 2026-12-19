using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using SaveOSC.ViewModels;
using SaveOSC.SQL_Integration;

namespace SaveOSC.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // When minimized: pause the OSC preview and disables the GUI.
        // When restored: resumes both.
        PropertyChanged += OnWindowStateChanged;
    }

    private void OnWindowStateChanged(object? sender, Avalonia.AvaloniaPropertyChangedEventArgs propEvent)
    {
        if (propEvent.Property != WindowStateProperty)
            return;

        if (DataContext is MainViewModel window)
        {
            window.SetMinimized(WindowState == WindowState.Minimized);
        }
    }

    private void CategoryHeader_PointerPressed(object? sender, PointerPressedEventArgs categoryBox)
    {
        // Toggle expansion when the category header is clicked, except when a button or the inline rename box is active
        if (categoryBox.Source is Button || categoryBox.Source is TextBox)
            return;

        if (sender is Control { DataContext: CategoryItem item })
        {
            item.ToggleExpand();
            categoryBox.Handled = true;
        }
    }

    private void RenameBox_KeyDown(object? sender, KeyEventArgs renameOptions)
    {
        if (sender is not TextBox box || box.DataContext is not CategoryItem item)
            return;

        if (renameOptions.Key == Key.Enter)
        {
            item.CommitRenameCommand.Execute(null);
            renameOptions.Handled = true;
        }
        else if (renameOptions.Key == Key.Escape)
        {
            item.CancelRenameCommand.Execute(null);
            renameOptions.Handled = true;
        }
    }

    private void CategoryMenu_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not CategoryItem category)
            return;

        var menu = new MenuFlyout();
        var exportItem = new MenuItem { Header = "Export category...", Tag = category };
        exportItem.Click += ExportCategory_Click;
        var renameItem = new MenuItem { Header = "Rename category", Tag = category };
        renameItem.Click += (_, _) => category.RenameCategoryCommand.Execute(null);
        var deleteItem = new MenuItem { Header = "Delete category", Tag = category };
        deleteItem.Click += (_, _) => category.DeleteCategoryCommand.Execute(null);
        menu.Items.Add(exportItem);
        menu.Items.Add(renameItem);
        menu.Items.Add(deleteItem);
        menu.ShowAt(button);
    }

    private async void ExportCategory_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: CategoryItem category })
            return;

        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = $"Export {category.Name}",
                SuggestedFileName = $"{category.Name}.SQLite",
                FileTypeChoices =
                [
                    new FilePickerFileType("SQLite database")
                    {
                        Patterns = ["*.SQLite", "*.sqlite", "*.db"]
                    }
                ]
            });

            if (file is null)
                return;

            category.Inner.ExportDatabase(file.Path.LocalPath);
            if (DataContext is MainViewModel viewModel)
                viewModel.StatusMessage = $"Exported category '{category.Name}'.";
        }
        catch (Exception error)
        {
            if (DataContext is MainViewModel viewModel)
                viewModel.StatusMessage = $"Export failed: {error.Message}";
        }
    }

    private async void ImportCategory_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Import category",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("SQLite database")
                    {
                        Patterns = ["*.SQLite", "*.sqlite", "*.db"]
                    }
                ]
            });

            if (files.Count > 0 && DataContext is MainViewModel viewModel)
                viewModel.ImportCategory(files[0].Path.LocalPath);
        }
        catch (Exception error)
        {
            if (DataContext is MainViewModel viewModel)
                viewModel.StatusMessage = $"Import failed: {error.Message}";
        }
    }
}
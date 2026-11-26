using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Capstone.Core.ViewModels;

namespace Capstone.Ui;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnNewRecipeButtonClicked(object? sender, RoutedEventArgs e)
    {
        MainTabs.SelectedIndex = 3;
    }

    private void OnSaveRecipeButtonClicked(object? sender, RoutedEventArgs e)
    {
        MainTabs.SelectedIndex = 0;
    }

    private void OnUncheckIngredientsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CatalogueViewModel vm && vm.DisplayedRecipe != null)
        {
            foreach (var ing in vm.DisplayedRecipe.Ingredients)
            {
                ing.IsChecked = false;
            }
        }

        if (sender is Visual visual)
        {
            var container = visual.FindAncestorOfType<Border>();
            if (container != null)
            {
                foreach (var cb in container.GetVisualDescendants().OfType<CheckBox>())
                {
                    cb.IsChecked = false;
                }
            }
        }
    }

    private void OnUncheckInstructionsClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Visual visual)
        {
            var container = visual.FindAncestorOfType<Border>();
            if (container != null)
            {
                foreach (var cb in container.GetVisualDescendants().OfType<CheckBox>())
                {
                    cb.IsChecked = false;
                }
            }
        }
    }

    private async void OnBrowsePhotoClicked(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Recipe Photo",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Images")
                {
                    Patterns = ["*.jpg", "*.jpeg", "*.png", "*.webp", "*.bmp"]
                }
            ]
        });

        if (files.Count > 0 && DataContext is CatalogueViewModel vm)
        {
            var localPath = files[0].Path.LocalPath;
            var imagesDir = Path.Combine(Directory.GetCurrentDirectory(), "images");
            if (File.Exists(Path.Combine(imagesDir, Path.GetFileName(localPath))))
            {
                vm.NewRecipePhotoPath = Path.GetFileName(localPath);
            }
            else
            {
                vm.NewRecipePhotoPath = localPath;
            }
        }
    }
}
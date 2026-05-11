using System.Collections.Specialized;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.ReactiveUI;
using KR_1.UI.ViewModels;
using ReactiveUI;

namespace KR_1.UI.Views;

public partial class SingleTestView : ReactiveUserControl<SingleTestViewModel>
{
    private static readonly SolidColorBrush CellOn = new(Color.Parse("#C47F3A"));
    private static readonly SolidColorBrush CellOff = new(Color.Parse("#2C2622"));
    private static readonly SolidColorBrush CellDiag = new(Color.Parse("#1A1612"));
    private static readonly SolidColorBrush BorderCol = new(Color.Parse("#433C36"));
    private bool rebuilding = false;

    public SingleTestView()
    {
        AvaloniaXamlLoader.Load(this);
        this.WhenActivated(disposables =>
        {
            if (this.ViewModel is null) return;
            var vm = this.ViewModel; // capture locally so dispose lambda is safe

            Observable.FromEventPattern<NotifyCollectionChangedEventHandler, NotifyCollectionChangedEventArgs>(
                h => vm.MatrixCells.CollectionChanged += h,
                h => vm.MatrixCells.CollectionChanged -= h)
                .Where(_ => vm.MatrixCells.Count == vm.MatrixSize * vm.MatrixSize)
                .Subscribe(_ => this.RebuildMatrixGrid())
                .DisposeWith(disposables);

            this.RebuildMatrixGrid();
        });
    }

    // ── Matrix grid ──────────────────────────────────────────────────────
    private void RebuildMatrixGrid()
    {
        if (this.rebuilding) return;
        this.rebuilding = true;

        try
        {
            var host = this.FindControl<ContentControl>("MatrixHost");
            if (host is null || this.ViewModel is null) return;

            int n = this.ViewModel.MatrixSize;
            if (this.ViewModel.MatrixCells.Count != n * n)
            {
                Console.WriteLine($"[MatrixGrid] Cell count mismatch: expected {n * n}, got {this.ViewModel.MatrixCells.Count}, skipping rebuild");
                return;
            }

            var panel = new Grid();
            for (int i = 0; i < n; i++)
            {
                panel.RowDefinitions.Add(new RowDefinition(28, GridUnitType.Pixel));
                panel.ColumnDefinitions.Add(new ColumnDefinition(28, GridUnitType.Pixel));
            }

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    bool isDiag = i == j;
                    bool val = this.ViewModel.MatrixCells[(i * n) + j];
                    var cell = new Border
                    {
                        Width = 26,
                        Height = 26,
                        Margin = new Thickness(1),
                        CornerRadius = new CornerRadius(3),
                        Background = isDiag ? CellDiag : val ? CellOn : CellOff,
                        BorderBrush = BorderCol,
                        BorderThickness = new Thickness(1),
                        Cursor = isDiag ? new Cursor(StandardCursorType.No) : new Cursor(StandardCursorType.Hand),
                        Tag = (i, j),
                    };
                    if (!isDiag)
                        cell.PointerPressed += this.OnCellClicked;

                    Grid.SetRow(cell, i);
                    Grid.SetColumn(cell, j);
                    panel.Children.Add(cell);
                }

                host.Content = panel;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MatrixGrid] Exception: {ex}");
        }
        finally
        {
            this.rebuilding = false;
        }
    }

    private void OnGenerateRandom(object? sender, RoutedEventArgs e)
        => this.ViewModel?.GenerateRandom();

    private void OnCellClicked(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { Tag: (int row, int col) } && this.ViewModel is not null)
            this.ViewModel.ToggleCell(row, col);
    }

    // ── Edge pairs ───────────────────────────────────────────────────────
    private void OnAddEdgePair(object? sender, RoutedEventArgs e)
    {
        try
        {
            this.ViewModel?.AddEdgePair();
        }
        catch (Exception ex)
        {
            Dialogs.ErrorDialog.ShowAsync("Invalid edge", ex.Message);
        }
    }

    private void OnRemoveEdgePair(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: EdgePairEntry entry })
            this.ViewModel?.RemoveEdgePair(entry);
    }

    // ── File browse ──────────────────────────────────────────────────────
    private async void OnBrowseFile(object? sender, RoutedEventArgs e)
    {
        try
        {
            var top = TopLevel.GetTopLevel(this)!;
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open graph file",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Graph binary") { Patterns = new[] { "*.bin", "*" } },
                },
            });
            if (files.Count > 0 && this.ViewModel is not null)
                this.ViewModel.LoadedFilePath = files[0].Path.LocalPath;
        }
        catch (Exception ex)
        {
            Dialogs.ErrorDialog.ShowAsync("Failed to open file", ex.Message);
        }
    }

    private async void OnSaveGraph(object? sender, RoutedEventArgs e)
    {
        if (this.ViewModel?.ResultGraph is null) return;
        try
        {
            var top = TopLevel.GetTopLevel(this)!;
            var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save graph",
                DefaultExtension = "bin",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Graph binary") { Patterns = new[] { "*.bin" } },
                },
            });
            if (file is not null)
                this.ViewModel.ResultGraph.SaveToFile(file.Path.LocalPath);
        }
        catch (Exception ex)
        {
            Dialogs.ErrorDialog.ShowAsync("Failed to save file", ex.Message);
        }
    }

    private async void OnSaveSolutionFile(object? sender, RoutedEventArgs e)
    {
        if (this.ViewModel?.ResultGraph is null) return;
        try
        {
            var top = TopLevel.GetTopLevel(this)!;
            var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save solution",
                DefaultExtension = "txt",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Text file") { Patterns = new[] { "*.txt" } },
                },
            });
            if (file is not null)
                await File.WriteAllTextAsync(file.Path.LocalPath, this.ViewModel.SolutionText);
        }
        catch (Exception ex)
        {
            Dialogs.ErrorDialog.ShowAsync("Failed to save solution", ex.Message);
        }
    }

    // ── Run ──────────────────────────────────────────────────────────────
    private void OnRun(object? sender, RoutedEventArgs e) => this.ViewModel?.Run();
}

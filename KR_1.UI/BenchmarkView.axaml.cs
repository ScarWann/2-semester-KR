using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.ReactiveUI;
using KR_1.UI.ViewModels;
using ReactiveUI;
using ScottPlot.Avalonia;

namespace KR_1.UI.Views;

public partial class BenchmarkView : ReactiveUserControl<BenchmarkViewModel>
{
    private AvaPlot? avaPlot;

    public BenchmarkView()
    {
        AvaloniaXamlLoader.Load(this);
        this.avaPlot = this.FindControl<AvaPlot>("PlotControl");

        this.WhenActivated(_ =>
        {
            if (this.ViewModel is null) return;

            // Reflect plot changes onto the AvaPlot control
            this.ViewModel.WhenAnyValue(vm => vm.Plot).Subscribe(plot =>
            {
                if (this.avaPlot is null || plot is null) return;
                this.avaPlot.Plot.Clear();
                foreach (var item in plot.GetPlottables())
                    this.avaPlot.Plot.Add.Plottable(item);
                this.avaPlot.Refresh();
            });

            // Update range header label when generator mode changes
            this.ViewModel.WhenAnyValue(vm => vm.GeneratorMode).Subscribe(mode =>
            {
                var header = this.FindControl<TextBlock>("RangeHeader");
                if (header is not null)
                    header.Text = mode == GeneratorMode.BySize ? "SIZE RANGE" : "DENSITY RANGE (%)";
            });
        });
    }

    private void OnRun(object? sender, RoutedEventArgs e) => this.ViewModel?.Run();
}

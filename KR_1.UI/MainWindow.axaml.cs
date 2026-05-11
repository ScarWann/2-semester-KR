using Avalonia.Markup.Xaml;
using Avalonia.ReactiveUI;
using KR_1.UI.ViewModels;

namespace KR_1.UI.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    public MainWindow() => AvaloniaXamlLoader.Load(this);
}

using ReactiveUI;

namespace KR_1.UI.ViewModels;

public class MainWindowViewModel : ReactiveObject
{
    public SingleTestViewModel SingleTest { get; } = new();

    public BenchmarkViewModel Benchmark { get; } = new();
}

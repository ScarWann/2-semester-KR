using CoverBenchmarking;
using DSL;
using ReactiveUI;
using ScottPlot;

namespace KR_1.UI.ViewModels;

public enum GeneratorMode
{
    BySize,
    ByDensity,
}

public enum BenchmarkSelector
{
    Comparisons,
    CoverSize,
    ElapsedMicroseconds,
}

public class BenchmarkViewModel : ReactiveObject
{
    private List<CoverBenchmarks[]>[]? cache; // [algorithmIndex][sizeIndex][testIndex];

    private AbstractGenerator<Graph, GraphType> BuildGenerator()
    => this.GeneratorMode == GeneratorMode.BySize
        ? new GraphGenerator(to: this.To, from: this.From, step: this.Step, type: this.GraphType)
        : new DensityGraphGenerator(size: this.FixedSize, from: this.From, to: this.To, step: this.Step);

    private Func<CoverBenchmarks, double> CurrentSelector() => this.Selector switch
    {
        BenchmarkSelector.Comparisons => b => b.Comparisons,
        BenchmarkSelector.CoverSize => b => b.CoverSize,
        BenchmarkSelector.ElapsedMicroseconds => b => b.Elapsed.TotalMicroseconds,
        _ => b => b.Comparisons,
    };

    // ── Generator mode ───────────────────────────────────────────────────
    public GeneratorMode GeneratorMode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    = GeneratorMode.BySize;

    // ── Shared range params ──────────────────────────────────────────────
    public int From { get; set => this.RaiseAndSetIfChanged(ref field, Math.Max(1, value)); } = 2;

    public int To { get; set => this.RaiseAndSetIfChanged(ref field, Math.Max(this.From + 1, value)); } = 15;

    public int Step { get; set => this.RaiseAndSetIfChanged(ref field, Math.Max(1, value)); } = 1;

    // ── BySize-specific ──────────────────────────────────────────────────
    public GraphType GraphType
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    = GraphType.Random;

    public IEnumerable<GraphType> GraphTypes => Enum.GetValues<GraphType>();

    // ── ByDensity-specific ───────────────────────────────────────────────
    public int FixedSize
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, Math.Max(2, value));
    }

    = 10;

    // ── Test count ───────────────────────────────────────────────────────
    public int TestCount
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, Math.Max(1, value));
    }

    = 1;

    // ── Selector ─────────────────────────────────────────────────────────
    public BenchmarkSelector Selector
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.Replot();
        }
    }

    = BenchmarkSelector.Comparisons;

    public IEnumerable<BenchmarkSelector> Selectors => Enum.GetValues<BenchmarkSelector>();

    // ── Plot ─────────────────────────────────────────────────────────────
    public AlgorithmPlot<Graph, GraphType, CoverBenchmarks>? Plot
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    // ── Algorithms ───────────────────────────────────────────────────────
    private static readonly Algorithm<Graph, CoverBenchmarks>[] Algorithms =
[
    new(CoverBenchmarking.Algorithms.ApproxVertexCover, name: "Approx"),
    new(CoverBenchmarking.Algorithms.GreedyVertexCover, name: "Greedy"),
    new(CoverBenchmarking.Algorithms.BacktrackingVertexCover, name: "Backtracking"),
    new(CoverBenchmarking.Algorithms.BacktrackingWithLowerBound, name: "Backtracking + LB"),
];

    // ── Run ──────────────────────────────────────────────────────────────
    public void Run()
    {
        var generator = this.BuildGenerator();
        int seed = Random.Shared.Next();
        var seededGenerator = generator.WithSeed(seed);
        var plot = new AlgorithmPlot<Graph, GraphType, CoverBenchmarks>();
        this.cache = new List<CoverBenchmarks[]>[Algorithms.Length];

        for (int i = 0; i < Algorithms.Length; i++)
            this.cache[i] = plot.AddAlgorithm(Algorithms[i], this.CurrentSelector(), seededGenerator, this.TestCount);

        this.Plot = plot;
    }

    private void Replot()
    {
        if (this.cache is null) return;
        var plot = new AlgorithmPlot<Graph, GraphType, CoverBenchmarks>();
        var generator = this.BuildGenerator();
        int[] range = generator.GetRange().ToArray();

        for (int i = 0; i < Algorithms.Length; i++)
        {
            var sel = this.CurrentSelector();
            var scatter = plot.Add.Scatter(
                range.Select(x => (double)x).ToArray(),
                this.cache[i].Select(perSize => perSize.Average(sel)).ToArray());
            scatter.LegendText = Algorithms[i].ToString();
        }

        this.Plot = plot;
    }
}

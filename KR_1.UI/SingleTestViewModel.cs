using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Platform.Storage;
using CoverBenchmarking;
using ReactiveUI;

namespace KR_1.UI.ViewModels;

public enum InputMode
{
    Matrix,
    EdgePairs,
    File,
}

public enum AlgorithmChoice
{
    Approx,
    Greedy,
    BacktrackingBasic,
    BacktrackingLowerBound,
}

public class EdgePairEntry : ReactiveObject
{
    public int U { get; set => this.RaiseAndSetIfChanged(ref field, value); }

    public int V { get; set => this.RaiseAndSetIfChanged(ref field, value); }
}

public class SingleTestViewModel : ReactiveObject
{
    // ── Input mode ───────────────────────────────────────────────────────
    public InputMode InputMode
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    = InputMode.Matrix;

    // ── Matrix input ─────────────────────────────────────────────────────
    public int MatrixSize
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, Math.Clamp(value, 2, 32));
            this.RebuildMatrix();
        }
    }

    = 4;

    // Flat list: [row * MatrixSize + col] = isEdge
    public ObservableCollection<bool> MatrixCells { get; } = new();

    public enum RandomGenerationMode { ByVertices, ByDensity }

    private RandomGenerationMode _randomMode = RandomGenerationMode.ByVertices;
    public RandomGenerationMode RandomMode
    {
        get => this._randomMode;
        set => this.RaiseAndSetIfChanged(ref this._randomMode, value);
    }

    private int _density = 50;
    public int Density
    {
        get => this._density;
        set => this.RaiseAndSetIfChanged(ref this._density, Math.Clamp(value, 1, 100));
    }

    private void RebuildMatrix()
    {
        this.MatrixCells.Clear();
        for (int i = 0; i < this.MatrixSize * this.MatrixSize; i++)
            this.MatrixCells.Add(false);
    }

    public void ToggleCell(int row, int col)
    {
        if (row == col) return; // no self-loops
        int idx = (row * this.MatrixSize) + col;
        int idxSym = (col * this.MatrixSize) + row;
        this.MatrixCells[idx] = !this.MatrixCells[idx];
        this.MatrixCells[idxSym] = this.MatrixCells[idx];
    }

    // ── Edge pair input ──────────────────────────────────────────────────
    public ObservableCollection<EdgePairEntry> EdgePairs { get; } = new();

    private string edgePairU = "0";
    private string edgePairV = "0";

    public string EdgePairU { get => this.edgePairU; set => this.RaiseAndSetIfChanged(ref this.edgePairU, value); }
    public string EdgePairV { get => this.edgePairV; set => this.RaiseAndSetIfChanged(ref this.edgePairV, value); }

    public int EdgePairVertexCount
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, Math.Max(2, value));
    }

    = 4;

    public void GenerateRandom()
    {
        Graph graph = this.RandomMode == RandomGenerationMode.ByDensity
            ? new DensityGraphGenerator(size: this.MatrixSize).Generate(this.Density)
            : new GraphGenerator(to: this.MatrixSize).Generate(this.MatrixSize, GraphType.Random);

        for (int i = 0; i < this.MatrixSize; i++)
        {
            for (int j = 0; j < this.MatrixSize; j++)
                this.MatrixCells[(i * this.MatrixSize) + j] = graph[i, j];
        }
    }

    public void AddEdgePair()
    {
        if (!int.TryParse(this.EdgePairU, out int u) || !int.TryParse(this.EdgePairV, out int v))
            throw new InvalidOperationException("Edge pair values must be valid integers.");
        if (u == v) return;
        if (u >= this.EdgePairVertexCount || v >= this.EdgePairVertexCount)
            throw new InvalidOperationException($"Vertex index must be less than {this.EdgePairVertexCount}.");
        this.EdgePairs.Add(new EdgePairEntry { U = u, V = v });
    }

    public void RemoveEdgePair(EdgePairEntry entry) => this.EdgePairs.Remove(entry);

    // ── File input ───────────────────────────────────────────────────────
    public string? LoadedFilePath
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    // ── Algorithm choice ─────────────────────────────────────────────────
    public AlgorithmChoice Algorithm
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    = AlgorithmChoice.Approx;

    // ── Results ──────────────────────────────────────────────────────────
    public Graph? ResultGraph
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public HashSet<int>? ResultCover
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    private CoverBenchmarks benchmarks;

    public CoverBenchmarks Benchmarks
    {
        get => this.benchmarks;
        set => this.RaiseAndSetIfChanged(ref this.benchmarks, value);
    }

    public bool HasResult
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string SolutionText =>
        $"Algorithm: {this.Algorithm}\n" +
        $"Cover size: {this.Benchmarks.CoverSize}\n" +
        $"Cover vertices: {string.Join(", ", this.ResultGraph?.VertexCover ?? [])}\n" +
        $"Comparisons: {this.Benchmarks.Comparisons}\n" +
        $"Elapsed: {this.Benchmarks.Elapsed.TotalMicroseconds:F1} µs\n\n" +
        $"Adjacency matrix:\n{this.ResultGraph}";

    // ── Run ──────────────────────────────────────────────────────────────
    public void Run()
    {
        try
        {
            var graph = this.BuildGraph();
            var (resultGraph, benchmarks) = this.Algorithm switch
            {
                AlgorithmChoice.Approx => Algorithms.ApproxVertexCover(graph),
                AlgorithmChoice.Greedy => Algorithms.GreedyVertexCover(graph),
                AlgorithmChoice.BacktrackingBasic => Algorithms.BacktrackingVertexCover(graph),
                AlgorithmChoice.BacktrackingLowerBound => Algorithms.BacktrackingWithLowerBound(graph),
                _ => throw new InvalidOperationException("Unknown algorithm"),
            };

            this.ResultGraph = resultGraph;
            this.ResultCover = resultGraph.VertexCover;
            this.Benchmarks = benchmarks;
            this.HasResult = true;
        }
        catch (Exception ex)
        {
            Views.Dialogs.ErrorDialog.ShowAsync("Failed to run algorithm", ex.Message);
        }
    }

    private Graph BuildGraph()
    {
        return this.InputMode switch
        {
            InputMode.Matrix => this.BuildFromMatrix(),
            InputMode.EdgePairs => this.BuildFromEdgePairs(),
            InputMode.File => new Graph(this.LoadedFilePath
                ?? throw new InvalidOperationException("No file loaded.")),
            _ => throw new InvalidOperationException("Unknown input mode"),
        };
    }

    private Graph BuildFromMatrix()
    {
        int n = this.MatrixSize;
        var adj = new bool[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                adj[i, j] = this.MatrixCells[(i * n) + j];
        }

        return new Graph(adj);
    }

    private Graph BuildFromEdgePairs()
    {
        if (this.EdgePairVertexCount < 2)
            throw new InvalidOperationException("Vertex count must be at least 2.");
        if (!this.EdgePairs.Any())
            throw new InvalidOperationException("No edge pairs defined.");
        return new Graph(this.EdgePairVertexCount, this.EdgePairs.Select(e => (e.U, e.V)));
    }

    public SingleTestViewModel() => this.RebuildMatrix();
}

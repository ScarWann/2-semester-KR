using ScottPlot;

namespace DSL;

public class AlgorithmPlot<TDataStructure, TTypes, TBenchmarks> : Plot
where TDataStructure : class
where TTypes : Enum
where TBenchmarks : struct
{
    public AlgorithmPlot()
    : base()
    {
        this.Legend.Alignment = Alignment.UpperLeft;
    }

    public void AddComplexities<TGenerator>(
        CompositeComplexity? complexity,
        TGenerator generationData,
        string name = "")
    where TGenerator : AbstractGenerator<TDataStructure, TTypes>
    {
        ArgumentNullException.ThrowIfNull(complexity);
        var safeComplexity = (CompositeComplexity)complexity;

        int[] generationRange = generationData.GetRange().ToArray();
        var omega = this.Add.Scatter(
            generationRange,
            generationRange.Select(e => safeComplexity.Omega(e))
                           .ToArray());
        omega.LegendText = (name == string.Empty) ? "Omega" : name + " Omega";

        var omicron = this.Add.Scatter(
            generationRange,
            generationRange.Select(e => safeComplexity.Omicron(e))
                           .ToArray());
        omicron.LegendText = (name == string.Empty) ? "Omicron" : name + " Omicron";

        var theta = this.Add.Scatter(
            generationRange,
            generationRange.Select(e => safeComplexity.Theta(e))
                           .ToArray());
        theta.LegendText = (name == string.Empty) ? "Theta" : name + " Theta";
    }

    public List<TBenchmarks[]> AddAlgorithm<TGenerator>(
        Algorithm<TDataStructure, TBenchmarks> algorithm,
        Func<TBenchmarks, double> selector,
        TGenerator generationData,
        int testCount = 1,
        bool addComplexities = false)
    where TGenerator : AbstractGenerator<TDataStructure, TTypes>
    {
        generationData.ResetSeed();
        var cached = new List<TBenchmarks[]>();
        int[] generationRange = generationData.GetRange().ToArray();

        if (!EqualityComparer<TTypes>.Default.Equals(generationData.Type, default))
        {
            var results = generationData
                .GenerateDataStructureRange(testCount)
                .Select(e => e.Select(ds => algorithm.GetBenchmarks(ds)).ToArray())
                .ToList();
            cached.AddRange(results);

            var scatter = this.Add.Scatter(
                generationRange,
                results.Select(e => e.Average(b => selector(b))).ToArray());
            scatter.LegendText = algorithm.ToString();
        }
        else
        {
            foreach (var val in Enum.GetValues(typeof(TTypes)).Cast<TTypes>().Skip(1))
            {
                var results = generationRange
                    .Select(i => generationData.Generate(i, testCount, val)
                        .Select(ds => algorithm.GetBenchmarks(ds)).ToArray())
                    .ToList();

                var scatter = this.Add.Scatter(
                    generationRange,
                    results.Select(e => e.Average(b => selector(b))).ToArray());
                scatter.LegendText = (algorithm.ToString() == string.Empty)
                    ? val.ToString()
                    : $"{algorithm} {val}";
            }
        }

        if (addComplexities)
            this.AddComplexities(algorithm.Complexity, generationData, algorithm.ToString());

        return cached;
    }

    /// <summary>
    /// Be aware that using addComplexities = true will add a complexity for every algorithm, not once.
    /// Apply AddComplexities separately if different algorithms have the same expected complexities to avoid cluttering the graph.
    /// </summary>
    public void AddAlgorithms<TGenerator>(
        Algorithm<TDataStructure, TBenchmarks>[] algorithms,
        Func<TBenchmarks, double> selector,
        TGenerator generationData,
        int testCount = 1,
        bool addComplexities = false)
    where TGenerator : AbstractGenerator<TDataStructure, TTypes>
    {
        foreach (var algorithm in algorithms)
        {
            this.AddAlgorithm(algorithm, selector, generationData, testCount, addComplexities);
        }
    }

    public void AddLambda<TGenerator>(
        Func<int, int> lambda,
        TGenerator generationData,
        string name = "")
    where TGenerator : AbstractGenerator<TDataStructure, TTypes>
    {
        int[] generationRange = generationData.GetRange().ToArray();
        var graph = this.Add.Scatter(
            generationRange,
            generationRange.Select(i => lambda(i)).ToArray());
        graph.LegendText = name;
    }
}

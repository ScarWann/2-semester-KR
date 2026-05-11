using KR_1;

namespace CoverBenchmarking;

public static class BenchmarkWarmup
{
    public static void Run()
    {
        var graph = new GraphGenerator(to: 10).Generate(10, GraphType.Random);
        Algorithms.ApproxVertexCover(graph);
        Algorithms.GreedyVertexCover(graph);
        Algorithms.BacktrackingVertexCover(graph);
        Algorithms.BacktrackingWithLowerBound(graph);
    }
}

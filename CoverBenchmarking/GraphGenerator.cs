using DSL;

namespace CoverBenchmarking;

public class GraphGenerator(int to, int from = 1, int step = 1, GraphType type = default, int? seed = default)
    : AbstractGenerator<Graph, GraphType>(from, to, step, type, seed)
{
    public override AbstractGenerator<Graph, GraphType> WithSeed(int seed)
        => new GraphGenerator(this.to, this.from, this.step, this.Type, seed);

    public override Graph Generate(int size, GraphType type)
    {
        var adjacency = type switch
        {
            GraphType.Random => this.GenerateConnected(size, density: 50),
            GraphType.Dense => this.GenerateConnected(size, density: 90),
            GraphType.Sparse => this.GenerateConnected(size, density: 10),
            GraphType.Complete => GenerateComplete(size),
            _ => throw new NotImplementedException($"Generation for {type} not implemented"),
        };
        return new Graph(adjacency);
    }

    private bool[,] GenerateConnected(int size, int density)
    {
        var adj = new bool[size, size];
        var rng = this.CreateRandom();

        // Start with a random spanning tree to guarantee connectivity
        var vertices = Enumerable.Range(0, size).OrderBy(_ => rng.Next()).ToList();
        for (int i = 1; i < size; i++)
        {
            int u = vertices[i];
            int v = vertices[rng.Next(0, i)];
            adj[u, v] = adj[v, u] = true;
        }

        // Add extra edges based on density
        for (int i = 0; i < size; i++)
        {
            for (int j = i + 1; j < size; j++)
            {
                if (!adj[i, j] && rng.Next(0, 100) < density)
                    adj[i, j] = adj[j, i] = true;
            }
        }

        return adj;
    }

    private static bool[,] GenerateComplete(int size)
    {
        var adj = new bool[size, size];
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
                if (i != j) adj[i, j] = true;
        }

        return adj;
    }
}

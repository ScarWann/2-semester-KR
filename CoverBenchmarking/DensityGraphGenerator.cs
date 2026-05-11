using DSL;

namespace CoverBenchmarking;

public class DensityGraphGenerator(int size, int from = 10, int to = 90, int step = 10, int? seed = default)
    : AbstractGenerator<Graph, GraphType>(from, to, step, GraphType.Random, seed)
{
    public override AbstractGenerator<Graph, GraphType> WithSeed(int seed)
        => new DensityGraphGenerator(size, this.from, this.to, this.step, seed);

    public override Graph Generate(int density, GraphType type)
        => this.Generate(density);

    public Graph Generate(int density)
    {
        var adj = new bool[size, size];
        var rng = this.CreateRandom();

        // Guarantee connectivity with a spanning tree first
        var vertices = Enumerable.Range(0, size).OrderBy(_ => rng.Next()).ToList();
        for (int i = 1; i < size; i++)
        {
            int u = vertices[i];
            int v = vertices[rng.Next(0, i)];
            adj[u, v] = adj[v, u] = true;
        }

        for (int i = 0; i < size; i++)
        {
            for (int j = i + 1; j < size; j++)
            {
                if (!adj[i, j] && rng.Next(0, 100) < density)
                    adj[i, j] = adj[j, i] = true;
            }
        }

        return new Graph(adj);
    }
}

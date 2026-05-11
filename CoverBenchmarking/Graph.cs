namespace CoverBenchmarking;

public class Graph
{
    private readonly bool[,] adjacency;

    // Construct from adjacency matrix directly
    public Graph(bool[,] adjacency)
    {
        if (adjacency.GetLength(0) != adjacency.GetLength(1))
            throw new ArgumentException("Adjacency matrix must be square.");
        this.adjacency = adjacency;
    }

    // Construct from edge pairs (0-indexed)
    public Graph(int vertexCount, IEnumerable<(int U, int V)> edges)
    {
        this.adjacency = new bool[vertexCount, vertexCount];
        foreach (var (u, v) in edges)
        {
            this.adjacency[u, v] = true;
            this.adjacency[v, u] = true;
        }
    }

    // Construct from binary file
    public Graph(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        int n = reader.ReadInt32();
        this.adjacency = new bool[n, n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                this.adjacency[i, j] = reader.ReadBoolean();
        }
    }

    public Graph(Graph source, HashSet<int> vertexCover)
    {
        this.adjacency = source.adjacency;
        this.VertexCover = vertexCover;
    }

    public int VertexCount => this.adjacency.GetLength(0);

    public HashSet<int>? VertexCover { get; init; }

    public bool this[int i, int j] => this.adjacency[i, j];

    public bool HasEdge(int i, int j) => this.adjacency[i, j];

    public void SaveToFile(string path)
    {
        using var writer = new BinaryWriter(File.OpenWrite(path));
        int n = this.VertexCount;
        writer.Write(n);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                writer.Write(this.adjacency[i, j]);
        }
    }

    public override string ToString()
    {
        int n = this.VertexCount;
        return string.Join("\n", Enumerable.Range(0, n)
            .Select(i => string.Join(" ", Enumerable.Range(0, n)
                .Select(j => this.adjacency[i, j] ? "1" : "0"))));
    }
}

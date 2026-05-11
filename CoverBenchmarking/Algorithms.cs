using System.Diagnostics;

namespace CoverBenchmarking;

public static class Algorithms
{
    // --- 1. Approx-Vertex-Cover (2-approximation) ---
    // Pick an arbitrary uncovered edge, add both endpoints, repeat
    public static (Graph DataStructure, CoverBenchmarks Benchmarks) ApproxVertexCover(Graph graph)
    {
        var sw = Stopwatch.StartNew();
        var b = default(CoverBenchmarks);
        int n = graph.VertexCount;
        var cover = new HashSet<int>();
        var covered = new bool[n, n];

        for (int u = 0; u < n; u++)
        {
            for (int v = u + 1; v < n; v++)
            {
                b.Comparisons++;
                if (!graph.HasEdge(u, v) || covered[u, v]) continue;

                // Add both endpoints and mark all their edges as covered
                cover.Add(u);
                cover.Add(v);
                for (int k = 0; k < n; k++)
                {
                    if (graph.HasEdge(u, k)) covered[u, k] = covered[k, u] = true;
                    if (graph.HasEdge(v, k)) covered[v, k] = covered[k, v] = true;
                }
            }
        }

        sw.Stop();
        b.CoverSize = cover.Count;
        b.Elapsed = sw.Elapsed;
        return (new Graph(graph, cover), b);
    }

    // --- 2. Greedy (highest residual degree) ---
    // Repeatedly pick the vertex covering the most remaining uncovered edges
    public static (Graph DataStructure, CoverBenchmarks Benchmarks) GreedyVertexCover(Graph graph)
    {
        var sw = Stopwatch.StartNew();
        var b = default(CoverBenchmarks);
        int n = graph.VertexCount;
        var cover = new HashSet<int>();
        var uncovered = new bool[n, n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                uncovered[i, j] = graph.HasEdge(i, j);
        }

        bool anyUncovered = true;
        while (anyUncovered)
        {
            // Find vertex with highest residual degree
            int best = -1, bestDegree = 0;
            for (int v = 0; v < n; v++)
            {
                if (cover.Contains(v)) continue;
                int degree = 0;
                for (int j = 0; j < n; j++)
                {
                    b.Comparisons++;
                    if (uncovered[v, j]) degree++;
                }

                b.Comparisons++;
                if (degree > bestDegree)
                {
                    best = v;
                    bestDegree = degree;
                }
            }

            if (best == -1 || bestDegree == 0) break;

            cover.Add(best);
            for (int j = 0; j < n; j++) uncovered[best, j] = uncovered[j, best] = false;

            anyUncovered = false;
            for (int i = 0; i < n && !anyUncovered; i++)
            {
                for (int j = i + 1; j < n && !anyUncovered; j++)
                    if (uncovered[i, j]) anyUncovered = true;
            }
        }

        sw.Stop();
        b.CoverSize = cover.Count;
        b.Elapsed = sw.Elapsed;
        return (new Graph(graph, cover), b);
    }

    // --- 3. Backtracking with early exit only ---
    public static (Graph DataStructure, CoverBenchmarks Benchmarks) BacktrackingVertexCover(Graph graph)
    {
        var sw = Stopwatch.StartNew();
        var b = default(CoverBenchmarks);
        int n = graph.VertexCount;

        var bestCover = Enumerable.Range(0, n).ToHashSet(); // worst case: all vertices
        var current = new HashSet<int>();
        var remaining = new bool[n, n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                remaining[i, j] = graph.HasEdge(i, j);
        }

        Backtrack();

        sw.Stop();
        b.CoverSize = bestCover.Count;
        b.Elapsed = sw.Elapsed;
        return (new Graph(graph, bestCover), b);

        void Backtrack()
        {
            int eu = -1, ev = -1;
            for (int i = 0; i < n && eu == -1; i++)
            {
                for (int j = i + 1; j < n && eu == -1; j++)
                {
                    b.Comparisons++;
                    if (remaining[i, j]) { eu = i; ev = j; }
                }
            }

            if (eu == -1)
            {
                if (current.Count < bestCover.Count)
                    bestCover = [.. current];
                return;
            }

            b.Comparisons++;
            if (current.Count >= bestCover.Count) return;

            foreach (int branch in new[] { eu, ev })
            {
                current.Add(branch);
                var removed = new List<(int, int)>();
                for (int j = 0; j < n; j++)
                {
                    if (remaining[branch, j])
                    {
                        remaining[branch, j] = remaining[j, branch] = false;
                        removed.Add((branch, j));
                    }
                }

                Backtrack();
                foreach (var (u, v) in removed) remaining[u, v] = remaining[v, u] = true;
                current.Remove(branch);
            }
        }
    }

    // --- 4. Backtracking with early exit + lower bound pruning ---
    public static (Graph DataStructure, CoverBenchmarks Benchmarks) BacktrackingWithLowerBound(Graph graph)
    {
        var sw = Stopwatch.StartNew();
        var b = default(CoverBenchmarks);
        int n = graph.VertexCount;

        var bestCover = Enumerable.Range(0, n).ToHashSet();
        var current = new HashSet<int>();
        var remaining = new bool[n, n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
                remaining[i, j] = graph.HasEdge(i, j);
        }

        Backtrack();

        sw.Stop();
        b.CoverSize = bestCover.Count;
        b.Elapsed = sw.Elapsed;
        return (new Graph(graph, bestCover), b);

        void Backtrack()
        {
            int eu = -1, ev = -1;
            int uncoveredEdges = 0, maxDegree = 0;
            for (int i = 0; i < n; i++)
            {
                int deg = 0;
                for (int j = 0; j < n; j++)
                {
                    b.Comparisons++;
                    if (remaining[i, j]) deg++;
                }

                if (deg > maxDegree) maxDegree = deg;
            }

            for (int i = 0; i < n && eu == -1; i++)
            {
                for (int j = i + 1; j < n && eu == -1; j++)
                    if (remaining[i, j]) { uncoveredEdges++; eu = i; ev = j; }
            }

            // finish counting after finding first edge
            if (eu != -1)
            {
                for (int i = eu; i < n; i++)
                {
                    for (int j = i == eu ? ev + 1 : i + 1; j < n; j++)
                        if (remaining[i, j]) uncoveredEdges++;
                }
            }

            if (eu == -1)
            {
                if (current.Count < bestCover.Count)
                    bestCover = [.. current];
                return;
            }

            b.Comparisons++;
            if (current.Count >= bestCover.Count) return;

            if (maxDegree > 0)
            {
                int lowerBound = (int)Math.Ceiling((double)uncoveredEdges / maxDegree);
                b.Comparisons++;
                if (current.Count + lowerBound > bestCover.Count) return;
            }

            foreach (int branch in new[] { eu, ev })
            {
                current.Add(branch);
                var removed = new List<(int, int)>();
                for (int j = 0; j < n; j++)
                {
                    if (remaining[branch, j])
                    {
                        remaining[branch, j] = remaining[j, branch] = false;
                        removed.Add((branch, j));
                    }
                }

                Backtrack();
                foreach (var (u, v) in removed) remaining[u, v] = remaining[v, u] = true;
                current.Remove(branch);
            }
        }
    }
}

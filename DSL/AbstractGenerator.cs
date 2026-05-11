namespace DSL;

public abstract class AbstractGenerator<TDataStructure, TTypes>(int from, int to, int step = 1, TTypes? type = default, int? seed = default)
where TDataStructure : class
where TTypes : Enum
{
    protected readonly int from = from;
    protected readonly int to = to;
    protected readonly int step = step;
    private int currentSeed;

    public int? Seed { get; } = seed;

    public TTypes? Type { get; } = type;

    public void ResetSeed() => this.currentSeed = this.Seed ?? 0;

    public abstract AbstractGenerator<TDataStructure, TTypes> WithSeed(int seed);

    public IEnumerable<int> GetRange()
        => DSLHelpers.Range(this.from, this.to, this.step);

    public TDataStructure[] GenerateDataStructureRange()
        => DSLHelpers.Range(this.from, this.to, this.step)
                  .Select(i => this.Generate(i, this.Type))
                  .ToArray();

    public TDataStructure[][] GenerateDataStructureRange(int amount)
        => DSLHelpers.Range(this.from, this.to, this.step)
                  .Select(i => this.Generate(i, amount, this.Type))
                  .ToArray();

    public abstract TDataStructure Generate(int size, TTypes? type = default);

    public TDataStructure[] Generate(int size, int amount, TTypes? type = default)
        => Enumerable.Range(0, amount)
                     .Select(_ => this.Generate(size, type))
                     .ToArray();

    protected Random CreateRandom()
    {
        if (!this.Seed.HasValue) return new Random();
        return new Random(this.currentSeed++);
    }
}

namespace FlowBoard.Domain;

public sealed class Column
{
    public const int NameMaxLength = 50;

    private readonly List<Card> _cards = [];

    private Column()
    {
    }

    public Guid Id { get; private set; }

    public Guid BoardId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public double Position { get; private set; }

    /// <summary>Row version, mapped to PostgreSQL's <c>xmin</c> system column.</summary>
    public uint Version { get; private set; }

    public IReadOnlyCollection<Card> Cards => _cards;

    public static Column Create(Guid boardId, string name, double position, Guid? id = null) => new()
    {
        Id = id ?? Guid.CreateVersion7(),
        BoardId = boardId,
        Name = name.Trim(),
        Position = position,
    };
}

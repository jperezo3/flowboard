namespace FlowBoard.Domain;

public sealed class Card
{
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 4000;

    private Card()
    {
    }

    public Guid Id { get; private set; }

    public Guid ColumnId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateOnly? DueDate { get; private set; }

    public CardPriority Priority { get; private set; }

    public double Position { get; private set; }

    public Guid? CreatedById { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Row version, mapped to PostgreSQL's <c>xmin</c> system column.</summary>
    public uint Version { get; private set; }

    public static Card Create(
        Guid columnId,
        string title,
        string? description,
        DateOnly? dueDate,
        CardPriority priority,
        double position,
        Guid? createdById,
        DateTimeOffset now,
        Guid? id = null) => new()
        {
            Id = id ?? Guid.CreateVersion7(),
            ColumnId = columnId,
            Title = title.Trim(),
            Description = Normalize(description),
            DueDate = dueDate,
            Priority = priority,
            Position = position,
            CreatedById = createdById,
            UpdatedAt = now,
        };

    public void Edit(string title, string? description, DateOnly? dueDate, CardPriority priority, DateTimeOffset now)
    {
        Title = title.Trim();
        Description = Normalize(description);
        DueDate = dueDate;
        Priority = priority;
        UpdatedAt = now;
    }

    public void MoveTo(Guid columnId, double position, DateTimeOffset now)
    {
        ColumnId = columnId;
        Position = position;
        UpdatedAt = now;
    }

    /// <summary>Used when a column is renumbered; does not count as a user edit.</summary>
    public void Reposition(double position) => Position = position;

    public bool IsOverdue(DateOnly today) => DueDate is { } due && due < today;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

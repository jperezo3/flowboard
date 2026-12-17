namespace FlowBoard.Domain;

public sealed class Board
{
    public const int NameMaxLength = 80;

    public static readonly IReadOnlyList<string> DefaultColumns = ["Por hacer", "En progreso", "Hecho"];

    private readonly List<BoardMember> _members = [];
    private readonly List<Column> _columns = [];

    private Board()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid OwnerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<BoardMember> Members => _members;

    public IReadOnlyCollection<Column> Columns => _columns;

    /// <summary>Creates a board owned by <paramref name="ownerId"/> with the three default columns.</summary>
    public static Board Create(string name, Guid ownerId, DateTimeOffset now, Guid? id = null)
    {
        var board = new Board
        {
            Id = id ?? Guid.CreateVersion7(),
            Name = name.Trim(),
            OwnerId = ownerId,
            CreatedAt = now,
        };

        board._members.Add(new BoardMember(board.Id, ownerId, BoardRole.Owner, now));

        var positions = Positioning.Spread(DefaultColumns.Count);
        for (var i = 0; i < DefaultColumns.Count; i++)
        {
            board._columns.Add(Column.Create(board.Id, DefaultColumns[i], positions[i]));
        }

        return board;
    }

    public bool IsMember(Guid userId) => _members.Any(m => m.UserId == userId);

    /// <summary>Adds a member. Requires <see cref="Members"/> to be loaded.</summary>
    /// <exception cref="InvalidOperationException">The user is already a member.</exception>
    public BoardMember AddMember(Guid userId, BoardRole role, DateTimeOffset now)
    {
        if (IsMember(userId))
        {
            throw new InvalidOperationException("The user is already a member of this board.");
        }

        var member = new BoardMember(Id, userId, role, now);
        _members.Add(member);
        return member;
    }
}

public sealed class BoardMember
{
    private BoardMember()
    {
    }

    internal BoardMember(Guid boardId, Guid userId, BoardRole role, DateTimeOffset joinedAt)
    {
        BoardId = boardId;
        UserId = userId;
        Role = role;
        JoinedAt = joinedAt;
    }

    public Guid BoardId { get; private set; }

    public Guid UserId { get; private set; }

    public BoardRole Role { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }
}

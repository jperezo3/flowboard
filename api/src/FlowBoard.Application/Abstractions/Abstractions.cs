using FlowBoard.Application.Dtos;
using FlowBoard.Domain;

namespace FlowBoard.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct);

    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct);

    void Add(User user);
}

public interface IBoardRepository
{
    void Add(Board board);

    /// <summary>The board with its columns and cards, or null.</summary>
    Task<Board?> GetFullAsync(Guid boardId, CancellationToken ct);

    Task<bool> ExistsAsync(Guid boardId, CancellationToken ct);

    /// <summary>The board with its members, tracked for update, or null.</summary>
    Task<Board?> GetWithMembersAsync(Guid boardId, CancellationToken ct);

    void AddMember(BoardMember member);

    /// <summary>The user's role on the board, or null when they are not a member.</summary>
    Task<BoardRole?> GetRoleAsync(Guid boardId, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<BoardSummaryDto>> ListForUserAsync(Guid userId, CancellationToken ct);

    Task<Column?> GetColumnAsync(Guid columnId, CancellationToken ct);
}

public sealed record CardLocation(Card Card, Guid BoardId);

public interface ICardRepository
{
    Task<CardLocation?> GetWithBoardAsync(Guid cardId, CancellationToken ct);

    /// <summary>Cards of a column ordered by position, tracked for update.</summary>
    Task<IReadOnlyList<Card>> GetByColumnOrderedAsync(Guid columnId, CancellationToken ct);

    Task<double?> GetMaxPositionAsync(Guid columnId, CancellationToken ct);

    Task<bool> ExistsAsync(Guid cardId, CancellationToken ct);

    void Add(Card card);

    void Remove(Card card);

    /// <summary>Makes the next save fail with a conflict if the stored version is not <paramref name="version"/>.</summary>
    void SetExpectedVersion(Card card, uint version);
}

public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">The row changed since it was read.</exception>
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed class ConcurrencyConflictException(Exception inner)
    : Exception("The entity was changed by someone else.", inner);

/// <summary>
/// Broadcasts board changes to the other connected members. Implemented with SignalR in the Api layer;
/// the implementation excludes the connection that made the change. Call only after saving.
/// </summary>
public interface IRealtimeNotifier
{
    Task CardCreatedAsync(Guid boardId, CardDto card, CancellationToken ct);

    Task CardUpdatedAsync(Guid boardId, CardDto card, CancellationToken ct);

    Task CardMovedAsync(Guid boardId, CardMovedEvent moved, CancellationToken ct);

    Task CardDeletedAsync(Guid boardId, Guid cardId, CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(User user);
}

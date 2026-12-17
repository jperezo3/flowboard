using FlowBoard.Domain;

namespace FlowBoard.Application.Dtos;

public sealed record UserDto(Guid Id, string Name, string Email);

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt, UserDto User);

public sealed record BoardSummaryDto(Guid Id, string Name, BoardRole Role, DateTimeOffset CreatedAt);

public sealed record BoardListDto(IReadOnlyList<BoardSummaryDto> Owned, IReadOnlyList<BoardSummaryDto> Shared);

public sealed record CardDto(
    Guid Id,
    Guid ColumnId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    CardPriority Priority,
    double Position,
    uint Version,
    DateTimeOffset UpdatedAt);

public sealed record ColumnDto(Guid Id, string Name, double Position, uint Version, IReadOnlyList<CardDto> Cards);

public sealed record BoardDto(Guid Id, string Name, BoardRole Role, IReadOnlyList<ColumnDto> Columns);

public sealed record MemberDto(Guid UserId, string Name, string Email, BoardRole Role);

public sealed record CardMovedEvent(Guid CardId, Guid ColumnId, double Position, uint Version);

internal static class DtoMapping
{
    public static UserDto ToDto(this User user) => new(user.Id, user.Name, user.Email);

    public static CardDto ToDto(this Card card) => new(
        card.Id,
        card.ColumnId,
        card.Title,
        card.Description,
        card.DueDate,
        card.Priority,
        card.Position,
        card.Version,
        card.UpdatedAt);

    public static ColumnDto ToDto(this Column column) => new(
        column.Id,
        column.Name,
        column.Position,
        column.Version,
        column.Cards.OrderBy(c => c.Position).Select(c => c.ToDto()).ToList());

    public static BoardDto ToDto(this Board board, BoardRole role) => new(
        board.Id,
        board.Name,
        role,
        board.Columns.OrderBy(c => c.Position).Select(c => c.ToDto()).ToList());
}

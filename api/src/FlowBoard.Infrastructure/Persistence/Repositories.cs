using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using Microsoft.EntityFrameworkCore;

namespace FlowBoard.Infrastructure.Persistence;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Email == normalizedEmail, ct);

    public void Add(User user) => db.Users.Add(user);
}

internal sealed class BoardRepository(AppDbContext db) : IBoardRepository
{
    public void Add(Board board) => db.Boards.Add(board);

    public Task<Board?> GetFullAsync(Guid boardId, CancellationToken ct) =>
        db.Boards
            .AsNoTracking()
            .Include(b => b.Columns)
            .ThenInclude(c => c.Cards)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == boardId, ct);

    public Task<bool> ExistsAsync(Guid boardId, CancellationToken ct) =>
        db.Boards.AnyAsync(b => b.Id == boardId, ct);

    public Task<Board?> GetWithMembersAsync(Guid boardId, CancellationToken ct) =>
        db.Boards.Include(b => b.Members).FirstOrDefaultAsync(b => b.Id == boardId, ct);

    public void AddMember(BoardMember member) => db.BoardMembers.Add(member);

    public async Task<BoardRole?> GetRoleAsync(Guid boardId, Guid userId, CancellationToken ct) =>
        await db.BoardMembers
            .Where(m => m.BoardId == boardId && m.UserId == userId)
            .Select(m => (BoardRole?)m.Role)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<BoardSummaryDto>> ListForUserAsync(Guid userId, CancellationToken ct) =>
        await (from m in db.BoardMembers
               join b in db.Boards on m.BoardId equals b.Id
               where m.UserId == userId
               orderby b.CreatedAt
               select new BoardSummaryDto(b.Id, b.Name, m.Role, b.CreatedAt))
            .ToListAsync(ct);

    public Task<Column?> GetColumnAsync(Guid columnId, CancellationToken ct) =>
        db.Columns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == columnId, ct);
}

internal sealed class CardRepository(AppDbContext db) : ICardRepository
{
    public async Task<CardLocation?> GetWithBoardAsync(Guid cardId, CancellationToken ct)
    {
        var row = await (from card in db.Cards
                         join column in db.Columns on card.ColumnId equals column.Id
                         where card.Id == cardId
                         select new { card, column.BoardId })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : new CardLocation(row.card, row.BoardId);
    }

    public async Task<IReadOnlyList<Card>> GetByColumnOrderedAsync(Guid columnId, CancellationToken ct) =>
        await db.Cards.Where(c => c.ColumnId == columnId).OrderBy(c => c.Position).ToListAsync(ct);

    public Task<double?> GetMaxPositionAsync(Guid columnId, CancellationToken ct) =>
        db.Cards.Where(c => c.ColumnId == columnId).MaxAsync(c => (double?)c.Position, ct);

    public Task<bool> ExistsAsync(Guid cardId, CancellationToken ct) =>
        db.Cards.AnyAsync(c => c.Id == cardId, ct);

    public void Add(Card card) => db.Cards.Add(card);

    public void Remove(Card card) => db.Cards.Remove(card);

    public void SetExpectedVersion(Card card, uint version) =>
        db.Entry(card).Property(c => c.Version).OriginalValue = version;
}

internal sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
    }
}

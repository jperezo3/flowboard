using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Common;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using FluentValidation;

namespace FlowBoard.Application.Boards;

public sealed record CreateBoardCommand(Guid UserId, string Name, Guid? Id = null);

public sealed class CreateBoardValidator : AbstractValidator<CreateBoardCommand>
{
    public CreateBoardValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Board.NameMaxLength).WithMessage($"El nombre admite máximo {Board.NameMaxLength} caracteres.");
    }
}

/// <summary>HU-04: a new board has three default columns and its creator is the owner.</summary>
public sealed class CreateBoardHandler(
    IBoardRepository boards,
    IUnitOfWork unitOfWork,
    IValidator<CreateBoardCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<BoardDto>> HandleAsync(CreateBoardCommand command, CancellationToken ct)
    {
        if (await validator.ValidateToErrorAsync(command, ct) is { } invalid)
        {
            return invalid;
        }

        if (command.Id is { } id && await boards.ExistsAsync(id, ct))
        {
            return new Error(ErrorType.Conflict, "board.exists", "Ya existe un tablero con ese id.");
        }

        var board = Board.Create(command.Name, command.UserId, clock.GetUtcNow(), command.Id);
        boards.Add(board);
        await unitOfWork.SaveChangesAsync(ct);

        return board.ToDto(BoardRole.Owner);
    }
}

/// <summary>HU-05: own boards and boards shared with me.</summary>
public sealed class ListBoardsHandler(IBoardRepository boards)
{
    public async Task<BoardListDto> HandleAsync(Guid userId, CancellationToken ct)
    {
        var all = await boards.ListForUserAsync(userId, ct);
        return new BoardListDto(
            all.Where(b => b.Role == BoardRole.Owner).ToList(),
            all.Where(b => b.Role != BoardRole.Owner).ToList());
    }
}

public sealed record InviteMemberCommand(Guid UserId, Guid BoardId, string Email, BoardRole Role = BoardRole.Member);

public sealed class InviteMemberValidator : AbstractValidator<InviteMemberCommand>
{
    public InviteMemberValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no es válido.")
            .MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Role).IsInEnum();
    }
}

/// <summary>HU-06: only the owner invites, and only registered users can be invited.</summary>
public sealed class InviteMemberHandler(
    IBoardRepository boards,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IValidator<InviteMemberCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<MemberDto>> HandleAsync(InviteMemberCommand command, CancellationToken ct)
    {
        var board = await boards.GetWithMembersAsync(command.BoardId, ct);
        if (board is null)
        {
            return Error.NotFound("el tablero");
        }

        var inviterRole = board.Members.FirstOrDefault(m => m.UserId == command.UserId)?.Role;
        if (inviterRole != BoardRole.Owner)
        {
            return new Error(ErrorType.Forbidden, "forbidden", "Solo el propietario puede invitar miembros.");
        }

        if (await validator.ValidateToErrorAsync(command, ct) is { } invalid)
        {
            return invalid;
        }

        var invitee = await users.GetByEmailAsync(User.NormalizeEmail(command.Email), ct);
        if (invitee is null)
        {
            return new Error(
                ErrorType.NotFound,
                "user.not_found",
                "No hay ninguna cuenta con ese email. Pídele que se registre primero.");
        }

        if (board.IsMember(invitee.Id))
        {
            return new Error(ErrorType.Conflict, "member.exists", "Esa persona ya es miembro del tablero.");
        }

        boards.AddMember(board.AddMember(invitee.Id, command.Role, clock.GetUtcNow()));
        await unitOfWork.SaveChangesAsync(ct);

        return new MemberDto(invitee.Id, invitee.Name, invitee.Email, command.Role);
    }
}

public sealed class GetBoardHandler(IBoardRepository boards)
{
    public async Task<Result<BoardDto>> HandleAsync(Guid userId, Guid boardId, CancellationToken ct)
    {
        var board = await boards.GetFullAsync(boardId, ct);
        if (board is null)
        {
            return Error.NotFound("el tablero");
        }

        var role = await boards.GetRoleAsync(boardId, userId, ct);
        if (role is null)
        {
            return Error.Forbidden();
        }

        return board.ToDto(role.Value);
    }
}

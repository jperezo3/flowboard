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

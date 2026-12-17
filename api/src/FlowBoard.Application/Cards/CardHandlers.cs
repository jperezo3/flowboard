using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Common;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using FluentValidation;

namespace FlowBoard.Application.Cards;

public sealed record CreateCardCommand(
    Guid UserId,
    Guid ColumnId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    CardPriority Priority,
    Guid? Id = null);

public sealed record UpdateCardCommand(
    Guid UserId,
    Guid CardId,
    string Title,
    string? Description,
    DateOnly? DueDate,
    CardPriority Priority,
    uint Version);

public sealed record MoveCardCommand(
    Guid UserId,
    Guid CardId,
    Guid TargetColumnId,
    Guid? BeforeCardId,
    Guid? AfterCardId,
    uint Version);

public sealed record DeleteCardCommand(Guid UserId, Guid CardId);

public sealed class CreateCardValidator : AbstractValidator<CreateCardCommand>
{
    public CreateCardValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(Card.TitleMaxLength).WithMessage($"El título admite máximo {Card.TitleMaxLength} caracteres.");
        RuleFor(x => x.Description).MaximumLength(Card.DescriptionMaxLength);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class UpdateCardValidator : AbstractValidator<UpdateCardCommand>
{
    public UpdateCardValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(Card.TitleMaxLength).WithMessage($"El título admite máximo {Card.TitleMaxLength} caracteres.");
        RuleFor(x => x.Description).MaximumLength(Card.DescriptionMaxLength);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

/// <summary>HU-09: create a card at the end of a column.</summary>
public sealed class CreateCardHandler(
    IBoardRepository boards,
    ICardRepository cards,
    IUnitOfWork unitOfWork,
    IRealtimeNotifier notifier,
    IValidator<CreateCardCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<CardDto>> HandleAsync(CreateCardCommand command, CancellationToken ct)
    {
        var column = await boards.GetColumnAsync(command.ColumnId, ct);
        if (column is null)
        {
            return Error.NotFound("la columna");
        }

        if (await boards.GetRoleAsync(column.BoardId, command.UserId, ct) is null)
        {
            return Error.Forbidden();
        }

        if (await validator.ValidateToErrorAsync(command, ct) is { } invalid)
        {
            return invalid;
        }

        if (command.Id is { } id && await cards.ExistsAsync(id, ct))
        {
            return new Error(ErrorType.Conflict, "card.exists", "Ya existe una tarjeta con ese id.");
        }

        var last = await cards.GetMaxPositionAsync(column.Id, ct);
        var card = Card.Create(
            column.Id,
            command.Title,
            command.Description,
            command.DueDate,
            command.Priority,
            Positioning.Between(last, null),
            command.UserId,
            clock.GetUtcNow(),
            command.Id);

        cards.Add(card);
        await unitOfWork.SaveChangesAsync(ct);

        var dto = card.ToDto();
        await notifier.CardCreatedAsync(column.BoardId, dto, ct);
        return dto;
    }
}

/// <summary>HU-10: edit a card, with optimistic concurrency.</summary>
public sealed class UpdateCardHandler(
    IBoardRepository boards,
    ICardRepository cards,
    IUnitOfWork unitOfWork,
    IRealtimeNotifier notifier,
    IValidator<UpdateCardCommand> validator,
    TimeProvider clock)
{
    public async Task<Result<CardDto>> HandleAsync(UpdateCardCommand command, CancellationToken ct)
    {
        var location = await cards.GetWithBoardAsync(command.CardId, ct);
        if (location is null)
        {
            return Error.NotFound("la tarjeta");
        }

        if (await boards.GetRoleAsync(location.BoardId, command.UserId, ct) is null)
        {
            return Error.Forbidden();
        }

        if (await validator.ValidateToErrorAsync(command, ct) is { } invalid)
        {
            return invalid;
        }

        var card = location.Card;
        cards.SetExpectedVersion(card, command.Version);
        card.Edit(command.Title, command.Description, command.DueDate, command.Priority, clock.GetUtcNow());

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return Error.VersionConflict();
        }

        var dto = card.ToDto();
        await notifier.CardUpdatedAsync(location.BoardId, dto, ct);
        return dto;
    }
}

/// <summary>HU-11: move a card to another column or position. Only one row changes unless the column must be renumbered.</summary>
public sealed class MoveCardHandler(
    IBoardRepository boards,
    ICardRepository cards,
    IUnitOfWork unitOfWork,
    IRealtimeNotifier notifier,
    TimeProvider clock)
{
    public async Task<Result<CardDto>> HandleAsync(MoveCardCommand command, CancellationToken ct)
    {
        var location = await cards.GetWithBoardAsync(command.CardId, ct);
        if (location is null)
        {
            return Error.NotFound("la tarjeta");
        }

        if (await boards.GetRoleAsync(location.BoardId, command.UserId, ct) is null)
        {
            return Error.Forbidden();
        }

        var target = await boards.GetColumnAsync(command.TargetColumnId, ct);
        if (target is null || target.BoardId != location.BoardId)
        {
            return InvalidMove("La columna destino no pertenece al tablero.");
        }

        var card = location.Card;
        var siblings = (await cards.GetByColumnOrderedAsync(target.Id, ct)).Where(c => c.Id != card.Id).ToList();

        if (!TryResolveNeighbours(siblings, command, out var beforeIndex, out var afterIndex))
        {
            return InvalidMove("Las tarjetas vecinas no están en la columna destino.");
        }

        var renumbered = new List<Card>();
        double? before = beforeIndex >= 0 ? siblings[beforeIndex].Position : null;
        double? after = afterIndex >= 0 ? siblings[afterIndex].Position : null;

        if (Positioning.NeedsRebalance(before, after))
        {
            var spread = Positioning.Spread(siblings.Count);
            for (var i = 0; i < siblings.Count; i++)
            {
                siblings[i].Reposition(spread[i]);
            }

            renumbered.AddRange(siblings);
            before = beforeIndex >= 0 ? siblings[beforeIndex].Position : null;
            after = afterIndex >= 0 ? siblings[afterIndex].Position : null;
        }

        cards.SetExpectedVersion(card, command.Version);
        card.MoveTo(target.Id, Positioning.Between(before, after), clock.GetUtcNow());

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return Error.VersionConflict();
        }

        foreach (var moved in renumbered.Append(card))
        {
            await notifier.CardMovedAsync(
                location.BoardId,
                new CardMovedEvent(moved.Id, moved.ColumnId, moved.Position, moved.Version),
                ct);
        }

        return card.ToDto();
    }

    private static Error InvalidMove(string message) =>
        new(ErrorType.Validation, "invalid_move", message);

    /// <summary>
    /// Finds the indexes of the cards that will sit right before and after the moved card.
    /// One neighbour is enough: the other is inferred from the column order. None means "append at the end".
    /// </summary>
    private static bool TryResolveNeighbours(List<Card> siblings, MoveCardCommand command, out int beforeIndex, out int afterIndex)
    {
        beforeIndex = command.BeforeCardId is { } b ? siblings.FindIndex(c => c.Id == b) : -1;
        afterIndex = command.AfterCardId is { } a ? siblings.FindIndex(c => c.Id == a) : -1;

        if ((command.BeforeCardId is not null && beforeIndex < 0) || (command.AfterCardId is not null && afterIndex < 0))
        {
            return false;
        }

        if (command.BeforeCardId is null && command.AfterCardId is null)
        {
            beforeIndex = siblings.Count - 1;
        }
        else if (command.AfterCardId is null)
        {
            afterIndex = beforeIndex + 1 < siblings.Count ? beforeIndex + 1 : -1;
        }
        else if (command.BeforeCardId is null)
        {
            beforeIndex = afterIndex - 1;
        }

        return beforeIndex < 0 || afterIndex < 0 || beforeIndex < afterIndex;
    }
}

/// <summary>HU-10: delete a card.</summary>
public sealed class DeleteCardHandler(
    IBoardRepository boards,
    ICardRepository cards,
    IUnitOfWork unitOfWork,
    IRealtimeNotifier notifier)
{
    public async Task<Result> HandleAsync(DeleteCardCommand command, CancellationToken ct)
    {
        var location = await cards.GetWithBoardAsync(command.CardId, ct);
        if (location is null)
        {
            return Error.NotFound("la tarjeta");
        }

        if (await boards.GetRoleAsync(location.BoardId, command.UserId, ct) is null)
        {
            return Error.Forbidden();
        }

        cards.Remove(location.Card);
        await unitOfWork.SaveChangesAsync(ct);

        await notifier.CardDeletedAsync(location.BoardId, command.CardId, ct);
        return Result.Success();
    }
}

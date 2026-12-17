using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Cards;
using FlowBoard.Application.Common;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using FluentAssertions;
using Moq;

namespace FlowBoard.Application.Tests;

public sealed class MoveCardHandlerTests
{
    private static readonly Guid BoardId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly Guid StrangerId = Guid.NewGuid();

    private readonly Mock<IBoardRepository> _boards = new();
    private readonly Mock<ICardRepository> _cards = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IRealtimeNotifier> _notifier = new();

    private readonly Column _todo = Column.Create(BoardId, "Por hacer", 1000);
    private readonly Column _doing = Column.Create(BoardId, "En progreso", 2000);

    public MoveCardHandlerTests()
    {
        _boards.Setup(b => b.GetRoleAsync(BoardId, MemberId, It.IsAny<CancellationToken>())).ReturnsAsync(BoardRole.Member);
        _boards.Setup(b => b.GetRoleAsync(BoardId, StrangerId, It.IsAny<CancellationToken>())).ReturnsAsync((BoardRole?)null);
        _boards.Setup(b => b.GetColumnAsync(_todo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_todo);
        _boards.Setup(b => b.GetColumnAsync(_doing.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_doing);
    }

    [Fact]
    public async Task A_member_moves_the_card_between_its_new_neighbours_and_the_others_are_notified()
    {
        var card = NewCard(_todo, 1000);
        var above = NewCard(_doing, 1000);
        var below = NewCard(_doing, 2000);
        Arrange(card, siblingsInTarget: [above, below]);

        var result = await Handler().HandleAsync(
            new MoveCardCommand(MemberId, card.Id, _doing.Id, above.Id, below.Id, Version: 7),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.ColumnId.Should().Be(_doing.Id);
        result.Value.Position.Should().Be(1500);

        _cards.Verify(c => c.SetExpectedVersion(card, 7u), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notifier.Verify(
            n => n.CardMovedAsync(
                BoardId,
                It.Is<CardMovedEvent>(e => e.CardId == card.Id && e.ColumnId == _doing.Id && e.Position == 1500),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task A_user_who_is_not_a_member_gets_forbidden_and_nothing_is_saved_or_broadcast()
    {
        var card = NewCard(_todo, 1000);
        Arrange(card, siblingsInTarget: []);

        var result = await Handler().HandleAsync(
            new MoveCardCommand(StrangerId, card.Id, _doing.Id, null, null, Version: 1),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        card.ColumnId.Should().Be(_todo.Id, "the card must stay where it was");

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_stale_version_returns_conflict_and_no_event()
    {
        var card = NewCard(_todo, 1000);
        Arrange(card, siblingsInTarget: []);
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        var result = await Handler().HandleAsync(
            new MoveCardCommand(MemberId, card.Id, _doing.Id, null, null, Version: 1),
            CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        _notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Without_neighbours_the_card_is_appended_at_the_end_of_the_column()
    {
        var card = NewCard(_todo, 1000);
        Arrange(card, siblingsInTarget: [NewCard(_doing, 1000), NewCard(_doing, 2000)]);

        var result = await Handler().HandleAsync(
            new MoveCardCommand(MemberId, card.Id, _doing.Id, null, null, Version: 1),
            CancellationToken.None);

        result.Value.Position.Should().Be(3000);
    }

    [Fact]
    public async Task When_neighbours_are_too_close_the_column_is_renumbered_first()
    {
        var card = NewCard(_todo, 1000);
        var above = NewCard(_doing, 1000);
        var below = NewCard(_doing, 1000 + 1e-7);
        Arrange(card, siblingsInTarget: [above, below]);

        var result = await Handler().HandleAsync(
            new MoveCardCommand(MemberId, card.Id, _doing.Id, above.Id, below.Id, Version: 1),
            CancellationToken.None);

        above.Position.Should().Be(1000);
        below.Position.Should().Be(2000);
        result.Value.Position.Should().Be(1500);
        _notifier.Verify(
            n => n.CardMovedAsync(BoardId, It.IsAny<CardMovedEvent>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task A_target_column_from_another_board_is_rejected()
    {
        var card = NewCard(_todo, 1000);
        var foreign = Column.Create(Guid.NewGuid(), "Ajena", 1000);
        Arrange(card, siblingsInTarget: []);
        _boards.Setup(b => b.GetColumnAsync(foreign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(foreign);

        var result = await Handler().HandleAsync(
            new MoveCardCommand(MemberId, card.Id, foreign.Id, null, null, Version: 1),
            CancellationToken.None);

        result.Error!.Type.Should().Be(ErrorType.Validation);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Card NewCard(Column column, double position) =>
        Card.Create(column.Id, "Tarjeta", null, null, CardPriority.Medium, position, null, DateTimeOffset.UtcNow);

    private void Arrange(Card card, IReadOnlyList<Card> siblingsInTarget)
    {
        _cards.Setup(c => c.GetWithBoardAsync(card.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CardLocation(card, BoardId));
        _cards.Setup(c => c.GetByColumnOrderedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(siblingsInTarget);
    }

    private MoveCardHandler Handler() =>
        new(_boards.Object, _cards.Object, _unitOfWork.Object, _notifier.Object, TimeProvider.System);
}

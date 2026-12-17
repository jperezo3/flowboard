using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Boards;
using FlowBoard.Application.Common;
using FlowBoard.Domain;
using FluentAssertions;
using Moq;

namespace FlowBoard.Application.Tests;

/// <summary>HU-06: only the owner invites, the email must belong to a registered user, no duplicates.</summary>
public sealed class InviteMemberHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private readonly User _owner = User.Create("Ana", "ana@flowboard.dev", "hash", Now);
    private readonly User _guest = User.Create("Luis", "luis@flowboard.dev", "hash", Now);
    private readonly Board _board;

    private readonly Mock<IBoardRepository> _boards = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public InviteMemberHandlerTests()
    {
        _board = Board.Create("Equipo", _owner.Id, Now);
        _boards.Setup(b => b.GetWithMembersAsync(_board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_board);
        _users.Setup(u => u.GetByEmailAsync(_guest.Email, It.IsAny<CancellationToken>())).ReturnsAsync(_guest);
    }

    [Fact]
    public async Task The_owner_invites_a_registered_user_who_becomes_a_member()
    {
        var result = await Handle(_owner.Id, "  LUIS@flowboard.dev ");

        result.IsSuccess.Should().BeTrue();
        result.Value.UserId.Should().Be(_guest.Id);
        result.Value.Role.Should().Be(BoardRole.Member);
        _board.IsMember(_guest.Id).Should().BeTrue();
        _boards.Verify(b => b.AddMember(It.Is<BoardMember>(m => m.UserId == _guest.Id && m.BoardId == _board.Id)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task A_member_who_is_not_the_owner_gets_forbidden()
    {
        var member = User.Create("Eva", "eva@flowboard.dev", "hash", Now);
        _board.AddMember(member.Id, BoardRole.Member, Now);

        var result = await Handle(member.Id, _guest.Email);

        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        NothingSaved();
    }

    [Fact]
    public async Task An_unregistered_email_gets_not_found_with_a_notice()
    {
        var result = await Handle(_owner.Id, "nadie@flowboard.dev");

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Message.Should().Contain("registre");
        NothingSaved();
    }

    [Fact]
    public async Task Inviting_someone_who_is_already_a_member_is_a_conflict()
    {
        _board.AddMember(_guest.Id, BoardRole.Member, Now);

        var result = await Handle(_owner.Id, _guest.Email);

        result.Error!.Type.Should().Be(ErrorType.Conflict);
        NothingSaved();
    }

    [Fact]
    public async Task An_invalid_email_is_a_validation_error()
    {
        var result = await Handle(_owner.Id, "no-es-un-email");

        result.Error!.Type.Should().Be(ErrorType.Validation);
        NothingSaved();
    }

    [Fact]
    public async Task An_unknown_board_is_not_found()
    {
        var result = await Handle(_owner.Id, _guest.Email, boardId: Guid.NewGuid());

        result.Error!.Type.Should().Be(ErrorType.NotFound);
        NothingSaved();
    }

    private Task<Result<Dtos.MemberDto>> Handle(Guid userId, string email, Guid? boardId = null) =>
        new InviteMemberHandler(_boards.Object, _users.Object, _unitOfWork.Object, new InviteMemberValidator(), TimeProvider.System)
            .HandleAsync(new InviteMemberCommand(userId, boardId ?? _board.Id, email), CancellationToken.None);

    private void NothingSaved()
    {
        _boards.Verify(b => b.AddMember(It.IsAny<BoardMember>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

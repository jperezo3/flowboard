using FlowBoard.Application.Auth;
using FlowBoard.Application.Boards;
using FlowBoard.Application.Cards;
using FlowBoard.Application.Dtos;
using FlowBoard.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FlowBoard.Api.Controllers;

public sealed record RegisterRequest(string Name, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record CreateBoardRequest(string Name, Guid? Id = null);

public sealed record InviteMemberRequest(string Email, BoardRole Role = BoardRole.Member);

public sealed record CreateCardRequest(
    string Title,
    string? Description,
    DateOnly? DueDate,
    CardPriority Priority = CardPriority.Medium,
    Guid? Id = null);

/// <summary>Replaces the editable fields of a card. <c>Version</c> is the one the client last saw.</summary>
public sealed record UpdateCardRequest(
    string Title,
    string? Description,
    DateOnly? DueDate,
    CardPriority Priority,
    uint Version);

/// <summary>
/// <c>BeforeCardId</c> is the card that will sit right above the moved one and <c>AfterCardId</c> the one right below.
/// Send one, both or none (none appends at the end of the column).
/// </summary>
public sealed record MoveCardRequest(Guid TargetColumnId, Guid? BeforeCardId, Guid? AfterCardId, uint Version);

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, RegisterHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(new RegisterCommand(request.Name, request.Email, request.Password), ct),
            StatusCodes.Status201Created);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request, LoginHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(new LoginCommand(request.Email, request.Password), ct));

    [HttpPost("demo")]
    [AllowAnonymous]
    public async Task<IActionResult> Demo(DemoLoginHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(ct));

    /// <summary>Lets the frontend check a stored token after a reload (HU-02).</summary>
    [HttpGet("me")]
    public ActionResult<UserDto> Me() => new UserDto(
        UserId,
        User.FindFirst(JwtRegisteredClaimNames.Name)?.Value ?? string.Empty,
        User.FindFirst(JwtRegisteredClaimNames.Email)?.Value ?? string.Empty);
}

[Route("api/boards")]
public sealed class BoardsController : ApiControllerBase
{
    [HttpGet]
    public async Task<BoardListDto> List(ListBoardsHandler handler, CancellationToken ct) =>
        await handler.HandleAsync(UserId, ct);

    [HttpPost]
    public async Task<IActionResult> Create(CreateBoardRequest request, CreateBoardHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(new CreateBoardCommand(UserId, request.Name, request.Id), ct),
            StatusCodes.Status201Created);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, GetBoardHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(UserId, id, ct));

    /// <summary>HU-06: the owner invites a registered user by email.</summary>
    [HttpPost("{id:guid}/members")]
    public async Task<IActionResult> InviteMember(Guid id, InviteMemberRequest request, InviteMemberHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(new InviteMemberCommand(UserId, id, request.Email, request.Role), ct),
            StatusCodes.Status201Created);
}

[Route("api/columns")]
public sealed class ColumnsController : ApiControllerBase
{
    [HttpPost("{id:guid}/cards")]
    public async Task<IActionResult> CreateCard(Guid id, CreateCardRequest request, CreateCardHandler handler, CancellationToken ct) =>
        ToActionResult(
            await handler.HandleAsync(
                new CreateCardCommand(UserId, id, request.Title, request.Description, request.DueDate, request.Priority, request.Id),
                ct),
            StatusCodes.Status201Created);
}

[Route("api/cards")]
public sealed class CardsController : ApiControllerBase
{
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCardRequest request, UpdateCardHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(
            new UpdateCardCommand(UserId, id, request.Title, request.Description, request.DueDate, request.Priority, request.Version),
            ct));

    [HttpPut("{id:guid}/position")]
    public async Task<IActionResult> Move(Guid id, MoveCardRequest request, MoveCardHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(
            new MoveCardCommand(UserId, id, request.TargetColumnId, request.BeforeCardId, request.AfterCardId, request.Version),
            ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, DeleteCardHandler handler, CancellationToken ct) =>
        ToActionResult(await handler.HandleAsync(new DeleteCardCommand(UserId, id), ct));
}

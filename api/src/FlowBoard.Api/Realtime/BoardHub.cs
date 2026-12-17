using FlowBoard.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FlowBoard.Api.Realtime;

/// <summary>
/// Only joins and leaves board groups. It never writes to the database: every change goes through REST
/// and is broadcast by <see cref="SignalRNotifier"/> after it is saved.
/// </summary>
[Authorize]
public sealed class BoardHub(IBoardRepository boards) : Hub
{
    public static string GroupName(Guid boardId) => $"board:{boardId}";

    public async Task JoinBoard(Guid boardId)
    {
        var sub = Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var userId)
            || await boards.GetRoleAsync(boardId, userId, Context.ConnectionAborted) is null)
        {
            throw new HubException("No eres miembro de este tablero.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(boardId), Context.ConnectionAborted);
    }

    public Task LeaveBoard(Guid boardId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(boardId), Context.ConnectionAborted);
}

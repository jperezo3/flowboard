using FlowBoard.Application.Abstractions;
using FlowBoard.Application.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace FlowBoard.Api.Realtime;

/// <summary>
/// SignalR implementation of <see cref="IRealtimeNotifier"/>. The client that made the change sends its
/// SignalR connection id in <see cref="ConnectionIdHeader"/>, and is excluded: it already applied the change optimistically.
/// </summary>
internal sealed class SignalRNotifier(
    IHubContext<BoardHub> hub,
    IHttpContextAccessor httpContextAccessor,
    ILogger<SignalRNotifier> logger) : IRealtimeNotifier
{
    public const string ConnectionIdHeader = "X-SignalR-Connection-Id";

    public Task CardCreatedAsync(Guid boardId, CardDto card, CancellationToken ct) =>
        SendAsync(boardId, "CardCreated", card, ct);

    public Task CardUpdatedAsync(Guid boardId, CardDto card, CancellationToken ct) =>
        SendAsync(boardId, "CardUpdated", card, ct);

    public Task CardMovedAsync(Guid boardId, CardMovedEvent moved, CancellationToken ct) =>
        SendAsync(boardId, "CardMoved", moved, ct);

    public Task CardDeletedAsync(Guid boardId, Guid cardId, CancellationToken ct) =>
        SendAsync(boardId, "CardDeleted", new { cardId }, ct);

    private async Task SendAsync(Guid boardId, string method, object payload, CancellationToken ct)
    {
        var group = BoardHub.GroupName(boardId);
        var origin = httpContextAccessor.HttpContext?.Request.Headers[ConnectionIdHeader].ToString();
        var clients = string.IsNullOrWhiteSpace(origin)
            ? hub.Clients.Group(group)
            : hub.Clients.GroupExcept(group, origin);

        try
        {
            await clients.SendAsync(method, payload, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The change is already saved; a failed broadcast must not turn the request into an error.
            // Clients resync on reconnect (HU-14).
            logger.LogWarning(ex, "Could not broadcast {Method} to {Group}", method, group);
        }
    }
}

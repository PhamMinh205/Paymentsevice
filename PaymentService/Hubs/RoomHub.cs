using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PaymentService.Hubs;

[Authorize]
public class RoomHub : Hub
{
    public Task JoinRoom(int roomId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"room-{roomId}");

    public Task LeaveRoom(int roomId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"room-{roomId}");
}

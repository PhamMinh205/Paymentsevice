using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Hubs;
using PaymentService.Models;

namespace PaymentService.Services.Rooms;

public interface IRoomEventService
{
    Task PublishAsync(int roomId, string actorUserId, RoomActivityAction action, string entityType,
        int? entityId, string description, object? snapshot = null);
}

public class RoomEventService : IRoomEventService
{
    private readonly PaymentDbContext _db;
    private readonly IHubContext<RoomHub> _hub;

    public RoomEventService(PaymentDbContext db, IHubContext<RoomHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task PublishAsync(int roomId, string actorUserId, RoomActivityAction action,
        string entityType, int? entityId, string description, object? snapshot = null)
    {
        _db.RoomActivities.Add(new RoomActivity
        {
            RoomId = roomId,
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Description = description,
            SnapshotJson = snapshot is null ? null : JsonSerializer.Serialize(snapshot)
        });

        var userIds = await _db.RoomMembers
            .Where(member => member.RoomId == roomId && member.IsActive && member.UserId != null)
            .Select(member => member.UserId!)
            .Distinct()
            .ToListAsync();

        foreach (var userId in userIds)
        {
            _db.RoomNotifications.Add(new RoomNotification
            {
                RoomId = roomId,
                UserId = userId,
                Message = description,
                Link = $"/Rooms/Details/{roomId}"
            });
        }

        await _db.SaveChangesAsync();
        await _hub.Clients.Group($"room-{roomId}").SendAsync("RoomChanged", new
        {
            roomId,
            description,
            action = action.ToString(),
            occurredAt = DateTimeOffset.UtcNow
        });
    }
}

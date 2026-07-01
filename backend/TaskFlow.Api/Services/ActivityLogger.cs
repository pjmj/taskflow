using System.Text.Json;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

/// <summary>
/// Writes append-only <see cref="ActivityEvent"/> rows. Every state change flows through here so
/// the audit trail is complete and the ETL pipeline (M5) has a single source of truth. The caller
/// is responsible for saving; this only stages the event on the context.
/// </summary>
public static class ActivityLogger
{
    public static void Record(TaskFlowDbContext db, string entityType, Guid entityId,
        string action, Guid? actorId, object? payload = null)
    {
        db.ActivityEvents.Add(new ActivityEvent
        {
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            ActorId = actorId,
            PayloadJson = payload is null ? "{}" : JsonSerializer.Serialize(payload)
        });
    }
}

using TSQR.Common.Events;
using TSQR.Support.Domain;

namespace TSQR.Support.WebApi.Notifications;

/// <summary>
/// Post-commit notification for an escalated incident. The platform has no
/// external notification transport yet, so the handler records the notification
/// in the application log and keeps the command transaction decoupled from
/// delivery concerns.
/// </summary>
public sealed class IncidentEscalatedNotificationHandler(
    ILogger<IncidentEscalatedNotificationHandler> logger)
    : IPostCommitDomainEventHandler<IncidentEscalatedDomainEvent>
{
    public ValueTask HandleAsync(
        IncidentEscalatedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "Incident {IncidentId} for {ServiceName} escalated to {AssignedTeam} (community {CommunityId}).",
            domainEvent.IncidentId.Value,
            domainEvent.ServiceName,
            domainEvent.AssignedTeam,
            domainEvent.CommunityId);
        return ValueTask.CompletedTask;
    }
}

public sealed class IncidentResolvedNotificationHandler(
    ILogger<IncidentResolvedNotificationHandler> logger)
    : IPostCommitDomainEventHandler<IncidentResolvedDomainEvent>
{
    public ValueTask HandleAsync(
        IncidentResolvedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Incident {IncidentId} for {ServiceName} resolved at {ResolvedAt:o} (community {CommunityId}).",
            domainEvent.IncidentId.Value,
            domainEvent.ServiceName,
            domainEvent.ResolvedAt,
            domainEvent.CommunityId);
        return ValueTask.CompletedTask;
    }
}

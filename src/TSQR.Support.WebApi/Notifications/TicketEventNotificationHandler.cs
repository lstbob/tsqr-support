using TSQR.Common.Events;

namespace TSQR.Support.WebApi.Notifications;

/// <summary>
/// Post-commit log notification for ticket lifecycle events. The platform has no
/// external notification transport yet, so domain events are recorded in the
/// application log while the command transaction remains decoupled from delivery.
/// </summary>
public sealed class TicketEventNotificationHandler<TEvent>(
    ILogger<TicketEventNotificationHandler<TEvent>> logger)
    : IPostCommitDomainEventHandler<TEvent>
    where TEvent : DomainEvent
{
    public ValueTask HandleAsync(
        TEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Ticket domain event {EventType}: {@DomainEvent}",
            typeof(TEvent).Name,
            domainEvent);
        return ValueTask.CompletedTask;
    }
}

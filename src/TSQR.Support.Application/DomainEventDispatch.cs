namespace TSQR.Support.Application;

internal static class DomainEventDispatch
{
    public static async Task DispatchPostCommitAsync(
        Entity entity,
        IDomainEventDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        if (entity.DomainEvents.Count == 0)
            return;

        var events = entity.DomainEvents.ToArray();
        entity.ClearDomainEvents();
        await dispatcher.DispatchPostCommitAsync(events, cancellationToken);
    }
}

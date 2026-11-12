namespace TSQR.Support.Application.Commands;

public record CreateIncidentCommand(
    DateTime OccurredOn,
    string ServiceName,
    int DurationMinutes,
    string Description,
    string AssignedTeam,
    int CommunityId);

public sealed class CreateIncidentHandler(
    IIncidentRepository incidents,
    IUnitOfWork uow) : IInteractor<CreateIncidentCommand, Result<int>>
{
    public async Task<Result<int>> ExecuteAsync(CreateIncidentCommand cmd, CancellationToken ct = default)
    {
        var createResult = Incident.Create(
            cmd.OccurredOn,
            cmd.ServiceName,
            cmd.DurationMinutes,
            cmd.Description,
            cmd.AssignedTeam,
            cmd.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var incident = createResult.Value;
        var id = await incidents.AddAsync(incident, ct);
        await uow.SaveChangesAsync(ct);
        return id;
    }
}

public record EscalateIncidentCommand(int Id, int CommunityId);

public sealed class EscalateIncidentHandler(
    IIncidentRepository incidents,
    IUnitOfWork uow,
    IDomainEventDispatcher dispatcher) : IInteractor<EscalateIncidentCommand, Result>
{
    public async Task<Result> ExecuteAsync(EscalateIncidentCommand cmd, CancellationToken ct = default)
    {
        if (cmd.CommunityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");

        var incident = await incidents.GetByIdAsync(new IncidentId(cmd.Id), cmd.CommunityId, ct);
        if (incident is null)
            return new NotFoundError("IncidentNotFound", "Incident not found.");

        var result = incident.Escalate();
        if (result.IsFailure)
            return result.Error;

        await incidents.UpdateAsync(incident, ct);
        await uow.SaveChangesAsync(ct);
        await DispatchDomainEventsAsync(incident, dispatcher, ct);
        return Result.Success();
    }

    internal static async Task DispatchDomainEventsAsync(
        Incident incident,
        IDomainEventDispatcher dispatcher,
        CancellationToken ct)
    {
        if (incident.DomainEvents.Count == 0)
            return;

        var events = incident.DomainEvents.ToArray();
        incident.ClearDomainEvents();
        await dispatcher.DispatchPostCommitAsync(events, ct);
    }
}

public record UpdateIncidentFindingsCommand(int Id, string Findings, int CommunityId);

public sealed class UpdateIncidentFindingsHandler(
    IIncidentRepository incidents,
    IUnitOfWork uow) : IInteractor<UpdateIncidentFindingsCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateIncidentFindingsCommand cmd, CancellationToken ct = default)
    {
        if (cmd.CommunityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");

        var incident = await incidents.GetByIdAsync(new IncidentId(cmd.Id), cmd.CommunityId, ct);
        if (incident is null)
            return new NotFoundError("IncidentNotFound", "Incident not found.");

        var result = incident.UpdateFindings(cmd.Findings);
        if (result.IsFailure)
            return result.Error;

        await incidents.UpdateAsync(incident, ct);
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public record ResolveIncidentCommand(int Id, DateTime ResolvedAt, int CommunityId);

public sealed class ResolveIncidentHandler(
    IIncidentRepository incidents,
    IUnitOfWork uow,
    IDomainEventDispatcher dispatcher) : IInteractor<ResolveIncidentCommand, Result>
{
    public async Task<Result> ExecuteAsync(ResolveIncidentCommand cmd, CancellationToken ct = default)
    {
        if (cmd.CommunityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");

        var incident = await incidents.GetByIdAsync(new IncidentId(cmd.Id), cmd.CommunityId, ct);
        if (incident is null)
            return new NotFoundError("IncidentNotFound", "Incident not found.");

        var result = incident.Resolve(cmd.ResolvedAt);
        if (result.IsFailure)
            return result.Error;

        await incidents.UpdateAsync(incident, ct);
        await uow.SaveChangesAsync(ct);
        await EscalateIncidentHandler.DispatchDomainEventsAsync(incident, dispatcher, ct);
        return Result.Success();
    }
}

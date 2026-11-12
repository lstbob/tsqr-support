namespace TSQR.Support.Domain;

/// <summary>
/// Incident aggregate. An incident starts in <see cref="IncidentStatus.Investigating"/>,
/// can be escalated to <see cref="IncidentStatus.Ongoing"/>, and is then resolved.
/// </summary>
public sealed class Incident : Entity<IncidentId>, IAggregateRoot
{
    public const int MaxServiceNameLength = 200;
    public const int MaxAssignedTeamLength = 200;

    public IncidentStatus State { get; private set; }
    public DateTime OccurredOn { get; private set; }
    public string ServiceName { get; private set; }
    public int DurationMinutes { get; private set; }
    public string Description { get; private set; }
    public string AssignedTeam { get; private set; }
    public string? Findings { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public int CommunityId { get; private set; }

    private Incident(
        IncidentId id,
        DateTime occurredOn,
        string serviceName,
        int durationMinutes,
        IncidentStatus state,
        string description,
        string assignedTeam,
        string? findings,
        DateTime? resolvedAt,
        int communityId) : base(id)
    {
        OccurredOn = occurredOn;
        ServiceName = serviceName;
        DurationMinutes = durationMinutes;
        State = state;
        Description = description;
        AssignedTeam = assignedTeam;
        Findings = findings;
        ResolvedAt = resolvedAt;
        CommunityId = communityId;
    }

    public static Result<Incident> Create(
        DateTime occurredOn,
        string serviceName,
        int durationMinutes,
        string description,
        string assignedTeam,
        int communityId)
    {
        if (occurredOn == default)
            return new ValidationError("OccurredOn", "Occurred-on date is required.");

        if (string.IsNullOrWhiteSpace(serviceName))
            return new ValidationError("ServiceName", "Service name is required.");
        if (serviceName.Trim().Length > MaxServiceNameLength)
            return new ValidationError("ServiceName", $"Service name cannot exceed {MaxServiceNameLength} characters.");

        if (durationMinutes < 0)
            return new ValidationError("DurationMinutes", "Duration cannot be negative.");

        if (string.IsNullOrWhiteSpace(description))
            return new ValidationError("Description", "Description is required.");

        if (string.IsNullOrWhiteSpace(assignedTeam))
            return new ValidationError("AssignedTeam", "Assigned team is required.");
        if (assignedTeam.Trim().Length > MaxAssignedTeamLength)
            return new ValidationError("AssignedTeam", $"Assigned team cannot exceed {MaxAssignedTeamLength} characters.");

        if (communityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");

        return new Incident(
            new IncidentId(0),
            occurredOn,
            serviceName.Trim(),
            durationMinutes,
            IncidentStatus.Investigating,
            description.Trim(),
            assignedTeam.Trim(),
            findings: null,
            resolvedAt: null,
            communityId);
    }

    public Result Escalate()
    {
        if (State != IncidentStatus.Investigating)
            return new ValidationError("State", "Only an investigating incident can be escalated.");

        State = IncidentStatus.Ongoing;
        AddDomainEvent(new IncidentEscalatedDomainEvent(Id, ServiceName, AssignedTeam, CommunityId));
        return Result.Success();
    }

    public Result UpdateFindings(string findings)
    {
        if (State == IncidentStatus.Resolved)
            return new ValidationError("State", "Resolved incidents cannot be updated.");

        if (string.IsNullOrWhiteSpace(findings))
            return new ValidationError("Findings", "Findings are required.");

        Findings = findings.Trim();
        return Result.Success();
    }

    public Result Resolve(DateTime resolvedAt)
    {
        if (State != IncidentStatus.Ongoing)
            return new ValidationError("State", "Only an ongoing incident can be resolved.");

        if (resolvedAt == default)
            return new ValidationError("ResolvedAt", "Resolution time is required.");
        if (resolvedAt < OccurredOn)
            return new ValidationError("ResolvedAt", "Resolution time cannot precede the incident.");

        State = IncidentStatus.Resolved;
        ResolvedAt = resolvedAt;
        AddDomainEvent(new IncidentResolvedDomainEvent(Id, ServiceName, resolvedAt, CommunityId));
        return Result.Success();
    }

    internal static Incident Rehydrate(
        int id,
        DateTime occurredOn,
        string serviceName,
        int durationMinutes,
        IncidentStatus state,
        string description,
        string assignedTeam,
        string? findings,
        DateTime? resolvedAt,
        int communityId)
        => new(
            new IncidentId(id),
            occurredOn,
            serviceName,
            durationMinutes,
            state,
            description,
            assignedTeam,
            findings,
            resolvedAt,
            communityId);
}

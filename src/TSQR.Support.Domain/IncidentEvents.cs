namespace TSQR.Support.Domain;

public sealed record IncidentEscalatedDomainEvent(
    IncidentId IncidentId,
    string ServiceName,
    string AssignedTeam,
    int CommunityId) : DomainEvent;

public sealed record IncidentResolvedDomainEvent(
    IncidentId IncidentId,
    string ServiceName,
    DateTime ResolvedAt,
    int CommunityId) : DomainEvent;

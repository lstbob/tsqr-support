namespace TSQR.Support.Domain;

public sealed record TicketCreatedDomainEvent(
    string Subject,
    TicketPriority Priority,
    int CommunityId) : DomainEvent;

public sealed record TicketAssignedDomainEvent(
    TicketId TicketId,
    string? AssignedTo,
    int CommunityId) : DomainEvent;

public sealed record TicketResolvedDomainEvent(
    TicketId TicketId,
    DateTime ResolvedAt,
    int CommunityId) : DomainEvent;

public sealed record TicketReopenedDomainEvent(
    TicketId TicketId,
    int CommunityId) : DomainEvent;

public sealed record TicketClosedDomainEvent(
    TicketId TicketId,
    int CommunityId) : DomainEvent;

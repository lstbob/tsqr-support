namespace TSQR.Support.Domain;

public interface ISupportQueries
{
    Task<IReadOnlyList<AppRow>> ListAppsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(int communityId, CancellationToken ct = default);
    Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(int? status, bool recent, int communityId, CancellationToken ct = default);
    Task<TicketDetailRow?> GetTicketAsync(int id, int communityId, CancellationToken ct = default);
    Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(CancellationToken ct = default);
}

public sealed record AppRow(int Id, string Name, string Description, int Status);
public sealed record ServiceStatusRow(int Id, string Name, int State, decimal UptimePercent30d, string? Summary);
public sealed record IncidentRow(
    int Id,
    DateTime OccurredOn,
    string ServiceName,
    int DurationMinutes,
    int Status,
    string Description,
    string AssignedTeam,
    string? Findings,
    DateTime? ResolvedAt);
public sealed record TicketListItemRow(int Id, string Subject, int Category, int Status, int Priority, string? SubmitterEmail, string? AssignedTo, DateTime ReportedAt, DateTime? ResolvedAt, string? Summary);
public sealed record TicketDetailRow(int Id, string Subject, int Category, int Status, int Priority, string? SubmitterEmail, Guid? SubmitterMemberId, string? AssignedTo, DateTime ReportedAt, DateTime? ResolvedAt, string Description, string? Summary);
public sealed record TeamMemberRow(int Id, string Initials, string Name, string RoleName);
public sealed record AboutContentRow(string Key, string Value);
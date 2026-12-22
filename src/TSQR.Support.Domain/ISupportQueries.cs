namespace TSQR.Support.Domain;

public static class Pagination
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var normalizedPage = page < DefaultPage ? DefaultPage : page;
        var normalizedPageSize = pageSize < 1
            ? DefaultPageSize
            : Math.Min(pageSize, MaxPageSize);

        return (normalizedPage, normalizedPageSize);
    }

    public static int Offset(int page, int pageSize)
    {
        var (normalizedPage, normalizedPageSize) = Normalize(page, pageSize);
        return (normalizedPage - 1) * normalizedPageSize;
    }
}

public interface ISupportQueries
{
    Task<IReadOnlyList<AppRow>> ListAppsAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(
        int communityId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(
        int? status,
        bool recent,
        int communityId,
        Guid? submitterMemberId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<TicketDetailRow?> GetTicketAsync(
        int id,
        int communityId,
        Guid? submitterMemberId,
        CancellationToken ct = default);

    Task<IReadOnlyList<TicketCommentRow>> ListTicketCommentsAsync(
        int ticketId,
        int communityId,
        Guid? submitterMemberId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default);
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
public sealed record TicketCommentRow(int Id, Guid AuthorMemberId, bool AuthorIsStaff, string Body, DateTime CreatedAt);
public sealed record TeamMemberRow(int Id, string Initials, string Name, string RoleName);
public sealed record AboutContentRow(string Key, string Value);
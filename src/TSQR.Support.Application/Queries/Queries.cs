using TSQR.Support.Domain;

namespace TSQR.Support.Application.Queries;

public record ListAppsQuery(
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public record ListServiceStatusesQuery(
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public record ListIncidentsQuery(
    int CommunityId,
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public sealed record TicketReader(Guid? MemberId, bool CanManage)
{
    public bool CanReadTickets => CanManage || MemberId is not null;

    public Guid? SubmitterFilter => CanManage ? null : MemberId;
}
public record ListTicketsQuery(
    int? Status,
    bool Recent,
    int CommunityId,
    TicketReader Reader,
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public record GetTicketQuery(int Id, int CommunityId, TicketReader Reader);
public record ListTicketCommentsQuery(
    int TicketId,
    int CommunityId,
    TicketReader Reader,
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public record ListTeamQuery(
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);
public record GetAboutContentQuery(
    int Page = Pagination.DefaultPage,
    int PageSize = Pagination.DefaultPageSize);

public record AppDto(int Id, string Name, string Description, string Status);
public record ServiceStatusDto(int Id, string Name, string State, string StateLabel, decimal UptimePercent30d, string? Summary, string DisplayLine);
public record IncidentDto(
    int Id,
    DateTime OccurredOn,
    string ServiceName,
    int DurationMinutes,
    int DurationDisplay,
    string Status,
    string StatusLabel,
    string Description,
    string AssignedTeam,
    string? Findings,
    DateTime? ResolvedAt);
public record PublicIncidentDto(
    int Id,
    DateTime OccurredOn,
    string ServiceName,
    int DurationMinutes,
    int DurationDisplay,
    string Status,
    string StatusLabel,
    string Description,
    DateTime? ResolvedAt)
{
    public static PublicIncidentDto From(IncidentDto incident) => new(
        incident.Id,
        incident.OccurredOn,
        incident.ServiceName,
        incident.DurationMinutes,
        incident.DurationDisplay,
        incident.Status,
        incident.StatusLabel,
        incident.Description,
        incident.ResolvedAt);
}
public record TicketListItemDto(int Id, string Subject, string Category, string CategoryLabel, string Status, string StatusLabel, int Priority, string PriorityLabel, string? SubmitterEmail, string? AssignedTo, string? AssignedDisplay, DateTime ReportedAt, DateTime? ResolvedAt, string? Summary);
public record TicketDetailDto(int Id, string Subject, string Category, string CategoryLabel, string Status, string StatusLabel, int Priority, string PriorityLabel, string? SubmitterEmail, Guid? SubmitterMemberId, string? AssignedTo, DateTime ReportedAt, DateTime? ResolvedAt, string Description, string? Summary);
public record TicketCommentDto(int Id, Guid AuthorMemberId, bool IsStaff, string Body, DateTime CreatedAt);
public record TeamMemberDto(int Id, string Initials, string Name, string RoleName);
public record AboutContentDto(string Key, string Value);

public static class Formatters
{
    public static string FormatDuration(int minutes)
    {
        var h = minutes / 60;
        var m = minutes % 60;
        if (h == 0) return $"{m}m";
        if (m == 0) return $"{h}h";
        return $"{h}h {m:D2}m";
    }
}
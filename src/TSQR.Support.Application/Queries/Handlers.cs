using TSQR.Support.Domain;

namespace TSQR.Support.Application.Queries;

public sealed class ListAppsHandler(ISupportQueries queries)
    : IInteractor<ListAppsQuery, IReadOnlyList<AppDto>>
{
    public async Task<IReadOnlyList<AppDto>> ExecuteAsync(ListAppsQuery q, CancellationToken ct = default)
    {
        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListAppsAsync(page, pageSize, ct);
        return rows.Select(r => new AppDto(r.Id, r.Name, r.Description, ((AppStatus)r.Status).ToLabel())).ToList();
    }
}

public sealed class ListServiceStatusesHandler(ISupportQueries queries)
    : IInteractor<ListServiceStatusesQuery, IReadOnlyList<ServiceStatusDto>>
{
    public async Task<IReadOnlyList<ServiceStatusDto>> ExecuteAsync(ListServiceStatusesQuery q, CancellationToken ct = default)
    {
        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListServiceStatusesAsync(page, pageSize, ct);
        return rows.Select(r =>
        {
            var state = (ServiceState)r.State;
            var label = state switch
            {
                ServiceState.Up => "Operational",
                ServiceState.Degraded => "Degraded",
                ServiceState.Down => "Down",
                _ => state.ToString(),
            };
            var displayLine = r.Summary ?? $"{label} — {r.UptimePercent30d}% uptime (last 30 days)";
            return new ServiceStatusDto(r.Id, r.Name, state.ToString(), state.ToLabel(), r.UptimePercent30d, r.Summary, displayLine);
        }).ToList();
    }
}

public sealed class ListIncidentsHandler(ISupportQueries queries)
    : IInteractor<ListIncidentsQuery, IReadOnlyList<IncidentDto>>
{
    public async Task<IReadOnlyList<IncidentDto>> ExecuteAsync(ListIncidentsQuery q, CancellationToken ct = default)
    {
        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListIncidentsAsync(q.CommunityId, page, pageSize, ct);
        return rows.Select(r => new IncidentDto(
            r.Id, r.OccurredOn, r.ServiceName, r.DurationMinutes, r.DurationMinutes,
            ((IncidentStatus)r.Status).ToString(),
            ((IncidentStatus)r.Status).ToLabel(),
            r.Description, r.AssignedTeam, r.Findings, r.ResolvedAt)).ToList();
    }
}

public sealed class ListTicketsHandler(ISupportQueries queries)
    : IInteractor<ListTicketsQuery, IReadOnlyList<TicketListItemDto>>
{
    public async Task<IReadOnlyList<TicketListItemDto>> ExecuteAsync(ListTicketsQuery q, CancellationToken ct = default)
    {
        if (!q.Reader.CanReadTickets)
            return [];

        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListTicketsAsync(
            q.Status, q.Recent, q.CommunityId, q.Reader.SubmitterFilter, page, pageSize, ct);
        return rows.Select(r => new TicketListItemDto(
            r.Id, r.Subject,
            ((TicketCategory)r.Category).ToString(), ((TicketCategory)r.Category).ToLabel(),
            ((TicketStatus)r.Status).ToString(), ((TicketStatus)r.Status).ToLabel(),
            r.Priority, ((TicketPriority)r.Priority).ToLabel(),
            r.SubmitterEmail, r.AssignedTo, r.AssignedTo,
            r.ReportedAt, r.ResolvedAt, r.Summary)).ToList();
    }
}

public sealed class GetTicketHandler(ISupportQueries queries)
    : IInteractor<GetTicketQuery, Result<TicketDetailDto>>
{
    public async Task<Result<TicketDetailDto>> ExecuteAsync(GetTicketQuery q, CancellationToken ct = default)
    {
        if (!q.Reader.CanReadTickets)
            return TicketNotFound();

        var r = await queries.GetTicketAsync(q.Id, q.CommunityId, q.Reader.SubmitterFilter, ct);
        if (r is null)
            return TicketNotFound();
        return new TicketDetailDto(
            r.Id, r.Subject,
            ((TicketCategory)r.Category).ToString(), ((TicketCategory)r.Category).ToLabel(),
            ((TicketStatus)r.Status).ToString(), ((TicketStatus)r.Status).ToLabel(),
            r.Priority, ((TicketPriority)r.Priority).ToLabel(),
            r.SubmitterEmail, r.SubmitterMemberId, r.AssignedTo, r.ReportedAt, r.ResolvedAt, r.Description, r.Summary);
    }

    private static NotFoundError TicketNotFound() => new("TicketNotFound", "Ticket not found.");
}

public sealed class ListTicketCommentsHandler(ISupportQueries queries)
    : IInteractor<ListTicketCommentsQuery, Result<IReadOnlyList<TicketCommentDto>>>
{
    public async Task<Result<IReadOnlyList<TicketCommentDto>>> ExecuteAsync(
        ListTicketCommentsQuery q,
        CancellationToken ct = default)
    {
        if (!q.Reader.CanReadTickets)
            return new NotFoundError("TicketNotFound", "Ticket not found.");

        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListTicketCommentsAsync(
            q.TicketId, q.CommunityId, q.Reader.SubmitterFilter, page, pageSize, ct);
        return rows
            .Select(r => new TicketCommentDto(r.Id, r.AuthorMemberId, r.AuthorIsStaff, r.Body, r.CreatedAt))
            .ToList();
    }
}

public sealed class ListTeamHandler(ISupportQueries queries)
    : IInteractor<ListTeamQuery, IReadOnlyList<TeamMemberDto>>
{
    public async Task<IReadOnlyList<TeamMemberDto>> ExecuteAsync(ListTeamQuery q, CancellationToken ct = default)
    {
        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.ListTeamAsync(page, pageSize, ct);
        return rows.Select(r => new TeamMemberDto(r.Id, r.Initials, r.Name, r.RoleName)).ToList();
    }
}

public sealed class GetAboutContentHandler(ISupportQueries queries)
    : IInteractor<GetAboutContentQuery, IReadOnlyList<AboutContentDto>>
{
    public async Task<IReadOnlyList<AboutContentDto>> ExecuteAsync(GetAboutContentQuery q, CancellationToken ct = default)
    {
        var (page, pageSize) = Pagination.Normalize(q.Page, q.PageSize);
        var rows = await queries.GetAboutContentAsync(page, pageSize, ct);
        return rows.Select(r => new AboutContentDto(r.Key, r.Value)).ToList();
    }
}
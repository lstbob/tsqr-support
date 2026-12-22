using Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class SupportQueries(ISqlUnitOfWork uow) : ISupportQueries
{
    public async Task<IReadOnlyList<AppRow>> ListAppsAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<AppRow>(
            """
            SELECT Id, Name, Description, Status
            FROM Apps
            ORDER BY Id
            LIMIT @PageSize OFFSET @Offset
            """,
            new { paging.PageSize, paging.Offset });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<ServiceStatusRow>(
            """
            SELECT Id, Name, State, UptimePercent30d, Summary
            FROM ServiceStatuses
            ORDER BY Id
            LIMIT @PageSize OFFSET @Offset
            """,
            new { paging.PageSize, paging.Offset });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(
        int communityId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<IncidentRow>(
            """
            SELECT Id, OccurredOn, ServiceName, DurationMinutes, Status,
                   Description, AssignedTeam, Findings, ResolvedAt
            FROM Incidents
            WHERE CommunityId = @CommunityId
              AND DeletedAt IS NULL
            ORDER BY OccurredOn DESC, Id DESC
            LIMIT @PageSize OFFSET @Offset
            """,
            new { CommunityId = communityId, paging.PageSize, paging.Offset });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(
        int? status,
        bool recent,
        int communityId,
        Guid? submitterMemberId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var sql =
            """
            SELECT Id, Subject, Category, Status, Priority, SubmitterEmail,
                   AssignedTo, ReportedAt, ResolvedAt, Summary
            FROM Tickets
            WHERE CommunityId = @CommunityId
              AND DeletedAt IS NULL
            """;

        if (submitterMemberId is not null)
            sql += " AND SubmitterMemberId = @SubmitterMemberId";

        if (status is > 0)
            sql += " AND Status = @Status";
        else if (recent)
            sql += " AND Status IN (1, 2)";

        sql += " ORDER BY ReportedAt DESC, Id DESC LIMIT @PageSize OFFSET @Offset";

        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<TicketListItemRow>(
            sql,
            new
            {
                Status = status,
                CommunityId = communityId,
                SubmitterMemberId = submitterMemberId,
                paging.PageSize,
                paging.Offset,
            });
        return rows.ToList();
    }

    public async Task<TicketDetailRow?> GetTicketAsync(
        int id,
        int communityId,
        Guid? submitterMemberId,
        CancellationToken ct = default)
    {
        var sql =
            """
            SELECT Id, Subject, Category, Status, Priority, SubmitterEmail,
                   SubmitterMemberId, AssignedTo, ReportedAt, ResolvedAt,
                   Description, Summary
            FROM Tickets
            WHERE Id = @Id
              AND CommunityId = @CommunityId
              AND DeletedAt IS NULL
            """;

        if (submitterMemberId is not null)
            sql += " AND SubmitterMemberId = @SubmitterMemberId";

        return await uow.Connection.QuerySingleOrDefaultAsync<TicketDetailRow>(
            sql,
            new { Id = id, CommunityId = communityId, SubmitterMemberId = submitterMemberId });
    }

    public async Task<IReadOnlyList<TicketCommentRow>> ListTicketCommentsAsync(
        int ticketId,
        int communityId,
        Guid? submitterMemberId,
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var sql =
            """
            SELECT c.Id, c.AuthorMemberId, c.AuthorIsStaff, c.Body, c.CreatedAt
            FROM TicketComments c
            JOIN Tickets t ON t.Id = c.TicketId
            WHERE t.Id = @TicketId
              AND t.CommunityId = @CommunityId
              AND t.DeletedAt IS NULL
            """;

        if (submitterMemberId is not null)
            sql += " AND t.SubmitterMemberId = @SubmitterMemberId";

        sql += " ORDER BY c.CreatedAt, c.Id LIMIT @PageSize OFFSET @Offset";

        var rows = await uow.Connection.QueryAsync<TicketCommentRow>(
            sql,
            new
            {
                TicketId = ticketId,
                CommunityId = communityId,
                SubmitterMemberId = submitterMemberId,
                paging.PageSize,
                paging.Offset,
            });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<TeamMemberRow>(
            """
            SELECT Id, Initials, Name, RoleName
            FROM TeamMembers
            ORDER BY Id
            LIMIT @PageSize OFFSET @Offset
            """,
            new { paging.PageSize, paging.Offset });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(
        int page = Pagination.DefaultPage,
        int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        var paging = Page(page, pageSize);
        var rows = await uow.Connection.QueryAsync<AboutContentRow>(
            """
            SELECT Key, Value
            FROM AboutContent
            ORDER BY Key
            LIMIT @PageSize OFFSET @Offset
            """,
            new { paging.PageSize, paging.Offset });
        return rows.ToList();
    }

    private static (int PageSize, int Offset) Page(int page, int pageSize)
    {
        var (normalizedPage, normalizedPageSize) = Pagination.Normalize(page, pageSize);
        return (normalizedPageSize, Pagination.Offset(normalizedPage, normalizedPageSize));
    }
}

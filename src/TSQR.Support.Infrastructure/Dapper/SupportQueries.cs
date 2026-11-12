using Dapper;
using TSQR.Support.Infrastructure.Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class SupportQueries(ISqlUnitOfWork uow) : ISupportQueries
{
    public async Task<IReadOnlyList<AppRow>> ListAppsAsync(CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<AppRow>(
            "SELECT Id, Name, Description, Status FROM Apps ORDER BY Id");
        return rows.ToList();
    }

    public async Task<IReadOnlyList<ServiceStatusRow>> ListServiceStatusesAsync(CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<ServiceStatusRow>(
            "SELECT Id, Name, State, UptimePercent30d, Summary FROM ServiceStatuses ORDER BY Id");
        return rows.ToList();
    }

    public async Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(int communityId, CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<IncidentRow>(
            "SELECT Id, OccurredOn, ServiceName, DurationMinutes, Status, Description, AssignedTeam, Findings, ResolvedAt FROM Incidents WHERE CommunityId = @CommunityId ORDER BY OccurredOn DESC",
            new { CommunityId = communityId });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(
        int? status, bool recent, int communityId, CancellationToken ct = default)
    {
        var sql = "SELECT Id, Subject, Category, Status, Priority, SubmitterEmail, AssignedTo, ReportedAt, ResolvedAt, Summary FROM Tickets WHERE CommunityId = @CommunityId";
        if (status is > 0)
            sql += " AND Status = @Status";
        else if (recent)
            sql += " AND Status IN (1, 2)";
        sql += " ORDER BY ReportedAt DESC LIMIT 50";
        var rows = await uow.Connection.QueryAsync<TicketListItemRow>(
            sql, new { Status = status, CommunityId = communityId });
        return rows.ToList();
    }

    public async Task<TicketDetailRow?> GetTicketAsync(int id, int communityId, CancellationToken ct = default)
    {
        return await uow.Connection.QuerySingleOrDefaultAsync<TicketDetailRow>(
            "SELECT Id, Subject, Category, Status, Priority, SubmitterEmail, SubmitterMemberId, AssignedTo, ReportedAt, ResolvedAt, Description, Summary FROM Tickets WHERE Id = @Id AND CommunityId = @CommunityId",
            new { Id = id, CommunityId = communityId });
    }

    public async Task<IReadOnlyList<TeamMemberRow>> ListTeamAsync(CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<TeamMemberRow>(
            "SELECT Id, Initials, Name, RoleName FROM TeamMembers ORDER BY Id");
        return rows.ToList();
    }

    public async Task<IReadOnlyList<AboutContentRow>> GetAboutContentAsync(CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<AboutContentRow>(
            "SELECT Key, Value FROM AboutContent ORDER BY Key");
        return rows.ToList();
    }
}
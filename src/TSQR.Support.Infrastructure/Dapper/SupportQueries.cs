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

    public async Task<IReadOnlyList<IncidentRow>> ListIncidentsAsync(CancellationToken ct = default)
    {
        var rows = await uow.Connection.QueryAsync<IncidentRow>(
            "SELECT Id, OccurredOn, ServiceName, DurationMinutes, Status FROM Incidents ORDER BY OccurredOn DESC");
        return rows.ToList();
    }

    public async Task<IReadOnlyList<TicketListItemRow>> ListTicketsAsync(int? status, bool recent, CancellationToken ct = default)
    {
        var sql = "SELECT Id, Subject, Category, Status, SubmitterEmail, AssignedTo, ReportedAt, ResolvedAt, Summary FROM Tickets";
        if (status is > 0)
            sql += " WHERE Status = @Status";
        else if (recent)
            sql += " WHERE Status IN (1, 2)";
        sql += " ORDER BY ReportedAt DESC LIMIT 50";
        var rows = await uow.Connection.QueryAsync<TicketListItemRow>(sql, new { Status = status });
        return rows.ToList();
    }

    public async Task<TicketDetailRow?> GetTicketAsync(int id, CancellationToken ct = default)
    {
        return await uow.Connection.QuerySingleOrDefaultAsync<TicketDetailRow>(
            "SELECT Id, Subject, Category, Status, SubmitterEmail, SubmitterMemberId::text AS SubmitterMemberId, AssignedTo, ReportedAt, ResolvedAt, Description, Summary FROM Tickets WHERE Id = @Id",
            new { Id = id });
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
using Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class IncidentRepository(ISqlUnitOfWork uow) : IIncidentRepository
{
    public async Task<Incident?> GetByIdAsync(
        IncidentId id,
        int communityId,
        CancellationToken cancellationToken = default)
    {
        var row = await uow.Connection.QuerySingleOrDefaultAsync<IncidentRecord>(
            """
            SELECT Id, OccurredOn, ServiceName, DurationMinutes, Status,
                   Description, AssignedTeam, Findings, ResolvedAt, CommunityId,
                   xmin::text::bigint AS RowVersion
            FROM Incidents
            WHERE Id = @Id
              AND CommunityId = @CommunityId
              AND DeletedAt IS NULL
            """,
            new { Id = id.Value, CommunityId = communityId });

        if (row is null)
            return null;

        var incident = Incident.Rehydrate(
            row.Id,
            row.OccurredOn,
            row.ServiceName,
            row.DurationMinutes,
            (IncidentStatus)row.Status,
            row.Description,
            row.AssignedTeam,
            row.Findings,
            row.ResolvedAt,
            row.CommunityId);

        incident.SetRowVersion(row.RowVersion);
        return incident;
    }

    public async Task<int> AddAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            """
            INSERT INTO Incidents
                (OccurredOn, ServiceName, DurationMinutes, Status, Description,
                 AssignedTeam, Findings, ResolvedAt, CommunityId)
            VALUES
                (@OccurredOn, @ServiceName, @DurationMinutes, @State, @Description,
                 @AssignedTeam, @Findings, @ResolvedAt, @CommunityId)
            RETURNING Id
            """,
            new
            {
                incident.OccurredOn,
                incident.ServiceName,
                incident.DurationMinutes,
                State = (int)incident.State,
                incident.Description,
                incident.AssignedTeam,
                incident.Findings,
                incident.ResolvedAt,
                incident.CommunityId,
            });

        if (id <= 0)
            throw new InvalidOperationException("Failed to persist the incident.");

        incident.SetAssignedId(new IncidentId(id));
        incident.SetRowVersion(await GetRowVersionAsync(id));
        return id;
    }

    public async Task UpdateAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        var newRowVersion = await uow.Connection.ExecuteScalarAsync<long>(
            """
            UPDATE Incidents
            SET OccurredOn = @OccurredOn,
                ServiceName = @ServiceName,
                DurationMinutes = @DurationMinutes,
                Status = @State,
                Description = @Description,
                AssignedTeam = @AssignedTeam,
                Findings = @Findings,
                ResolvedAt = @ResolvedAt
            WHERE Id = @Id
              AND CommunityId = @CommunityId
              AND DeletedAt IS NULL
              AND xmin::text::bigint = @RowVersion
            RETURNING xmin::text::bigint
            """,
            new
            {
                Id = incident.Id.Value,
                incident.OccurredOn,
                incident.ServiceName,
                incident.DurationMinutes,
                State = (int)incident.State,
                incident.Description,
                incident.AssignedTeam,
                incident.Findings,
                incident.ResolvedAt,
                incident.CommunityId,
                incident.RowVersion,
            });

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException("Incidents");

        incident.SetRowVersion(newRowVersion);
    }

    private Task<long> GetRowVersionAsync(int id) =>
        uow.Connection.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Incidents WHERE Id = @Id",
            new { Id = id });

    private sealed class IncidentRecord
    {
        public int Id { get; set; }
        public DateTime OccurredOn { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int Status { get; set; }
        public string Description { get; set; } = string.Empty;
        public string AssignedTeam { get; set; } = string.Empty;
        public string? Findings { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public int CommunityId { get; set; }
        public long RowVersion { get; set; }
    }
}

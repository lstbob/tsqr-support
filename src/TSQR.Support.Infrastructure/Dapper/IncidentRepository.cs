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
                   Description, AssignedTeam, Findings, ResolvedAt, CommunityId
            FROM Incidents
            WHERE Id = @Id AND CommunityId = @CommunityId
            """,
            new { Id = id.Value, CommunityId = communityId });

        return row is null
            ? null
            : Incident.Rehydrate(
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

        incident.SetAssignedId(new IncidentId(id));
        return id;
    }

    public async Task UpdateAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        await uow.Connection.ExecuteAsync(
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
            WHERE Id = @Id AND CommunityId = @CommunityId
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
            });
    }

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
    }
}

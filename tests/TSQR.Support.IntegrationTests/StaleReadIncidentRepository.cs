using Dapper;
using Npgsql;
using TSQR.Support.Domain;

namespace TSQR.Support.IntegrationTests;

public sealed class StaleReadIncidentRepository(IIncidentRepository inner, string connectionString) : IIncidentRepository
{
    public async Task<Incident?> GetByIdAsync(
        IncidentId id,
        int communityId,
        CancellationToken cancellationToken = default)
    {
        var incident = await inner.GetByIdAsync(id, communityId, cancellationToken);

        await using var other = new NpgsqlConnection(connectionString);
        await other.ExecuteAsync(
            "UPDATE Incidents SET Description = Description WHERE Id = @Id",
            new { Id = id.Value });

        return incident;
    }

    public Task<int> AddAsync(Incident incident, CancellationToken cancellationToken = default) =>
        inner.AddAsync(incident, cancellationToken);

    public Task UpdateAsync(Incident incident, CancellationToken cancellationToken = default) =>
        inner.UpdateAsync(incident, cancellationToken);
}

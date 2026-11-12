namespace TSQR.Support.Domain;

public interface IIncidentRepository
{
    Task<Incident?> GetByIdAsync(
        IncidentId id,
        int communityId,
        CancellationToken cancellationToken = default);

    Task<int> AddAsync(
        Incident incident,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Incident incident,
        CancellationToken cancellationToken = default);
}

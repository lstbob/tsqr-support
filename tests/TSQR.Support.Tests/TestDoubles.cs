using TSQR.Common.Events;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

internal sealed class FakeTicketRepository : IRepository<Ticket, TicketId>
{
    public FakeUnitOfWork UnitOfWork { get; } = new();
    IUnitOfWork IRepository<Ticket, TicketId>.UnitOfWork => UnitOfWork;
    public Ticket? Ticket { get; set; }
    public int NextId { get; set; } = 1;

    public List<Ticket> Added { get; } = [];
    public List<Ticket> Updated { get; } = [];
    public List<Ticket> Deleted { get; } = [];

    public int GetByIdCalls { get; private set; }
    public TicketId? LastRequestedId { get; private set; }

    public Task<Ticket?> GetByIdAsync(TicketId id, CancellationToken cancellationToken = default)
    {
        GetByIdCalls++;
        LastRequestedId = id;
        return Task.FromResult(Ticket);
    }

    public Task AddAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        ticket.SetAssignedId(new TicketId(NextId));
        Added.Add(ticket);
        Ticket = ticket;
        return Task.CompletedTask;
    }

    public void Update(Ticket ticket)
    {
        Updated.Add(ticket);
        Ticket = ticket;
    }

    public void Delete(Ticket ticket)
    {
        Deleted.Add(ticket);
        Ticket = null;
    }
}

internal sealed class FakeContactMessagesRepository : IContactMessagesRepository
{
    public int NextMessageId { get; set; } = 1;
    public List<ContactMessageRow> Added { get; } = [];

    public Task<int> AddAsync(
        string name,
        string email,
        string message,
        TicketId ticketId,
        CancellationToken cancellationToken = default)
    {
        Added.Add(new ContactMessageRow(name, email, message, ticketId));
        return Task.FromResult(NextMessageId);
    }

    internal sealed record ContactMessageRow(
        string Name,
        string Email,
        string Message,
        TicketId TicketId);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }
    public bool FailOnSave { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (FailOnSave)
        {
            throw new InvalidOperationException("Save failed.");
        }

        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeIncidentRepository : IIncidentRepository
{
    public Incident? Incident { get; set; }
    public int NextId { get; set; } = 1;

    public int AddCalls { get; private set; }
    public int UpdateCalls { get; private set; }
    public IncidentId? LastRequestedId { get; private set; }
    public int? LastRequestedCommunityId { get; private set; }

    public Task<Incident?> GetByIdAsync(
        IncidentId id,
        int communityId,
        CancellationToken cancellationToken = default)
    {
        LastRequestedId = id;
        LastRequestedCommunityId = communityId;
        return Task.FromResult(Incident);
    }

    public Task<int> AddAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        AddCalls++;
        incident.SetAssignedId(new IncidentId(NextId));
        Incident = incident;
        return Task.FromResult(NextId);
    }

    public Task UpdateAsync(Incident incident, CancellationToken cancellationToken = default)
    {
        UpdateCalls++;
        Incident = incident;
        return Task.CompletedTask;
    }
}

internal sealed class RecordingDomainEventDispatcher : IDomainEventDispatcher
{
    public List<IDomainEvent> InTransactionEvents { get; } = [];
    public List<IDomainEvent> PostCommitEvents { get; } = [];

    public ValueTask DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        InTransactionEvents.AddRange(domainEvents);
        return ValueTask.CompletedTask;
    }

    public ValueTask DispatchPostCommitAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        PostCommitEvents.AddRange(domainEvents);
        return ValueTask.CompletedTask;
    }
}

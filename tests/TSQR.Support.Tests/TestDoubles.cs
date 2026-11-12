using TSQR.Common.Events;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

internal sealed class FakeTicketsRepository : ITicketsRepository
{
    public FakeUnitOfWork UnitOfWork { get; } = new();

    public int NextTicketId { get; set; } = 1;
    public int NextMessageId { get; set; } = 1;
    public bool UpdateResult { get; set; }

    public int CreateTicketCalls { get; private set; }
    public int UpdateTicketStatusCalls { get; private set; }
    public int CreateContactMessageCalls { get; private set; }
    public int CreateGeneralTicketFromContactCalls { get; private set; }

    public string? LastTicketSubject { get; private set; }
    public int? LastTicketCategory { get; private set; }
    public string? LastTicketDescription { get; private set; }
    public string? LastTicketEmail { get; private set; }
    public Guid? LastTicketMemberId { get; private set; }
    public string? LastTicketAssignedTo { get; private set; }
    public int? LastTicketCommunityId { get; private set; }

    public int? LastUpdateId { get; private set; }
    public int? LastUpdateStatus { get; private set; }
    public string? LastUpdateAssignedTo { get; private set; }
    public int? LastUpdateCommunityId { get; private set; }

    public string? LastMessageName { get; private set; }
    public string? LastMessageEmail { get; private set; }
    public string? LastMessageBody { get; private set; }
    public int? LastMessageLinkedTicketId { get; private set; }

    public List<string> Calls { get; } = [];

    public Task<int> CreateTicketAsync(
        string subject,
        int category,
        string description,
        string? submitterEmail,
        Guid? submitterMemberId,
        string? assignedTo,
        int communityId)
    {
        Calls.Add(nameof(CreateTicketAsync));
        CreateTicketCalls++;
        LastTicketSubject = subject;
        LastTicketCategory = category;
        LastTicketDescription = description;
        LastTicketEmail = submitterEmail;
        LastTicketMemberId = submitterMemberId;
        LastTicketAssignedTo = assignedTo;
        LastTicketCommunityId = communityId;
        return Task.FromResult(NextTicketId);
    }

    public Task<bool> UpdateTicketStatusAsync(
        int id, int status, string? assignedTo, int communityId)
    {
        Calls.Add(nameof(UpdateTicketStatusAsync));
        UpdateTicketStatusCalls++;
        LastUpdateId = id;
        LastUpdateStatus = status;
        LastUpdateAssignedTo = assignedTo;
        LastUpdateCommunityId = communityId;
        return Task.FromResult(UpdateResult);
    }

    public Task<int> CreateContactMessageAsync(
        string name, string email, string message, int? linkedTicketId)
    {
        Calls.Add(nameof(CreateContactMessageAsync));
        CreateContactMessageCalls++;
        LastMessageName = name;
        LastMessageEmail = email;
        LastMessageBody = message;
        LastMessageLinkedTicketId = linkedTicketId;
        return Task.FromResult(NextMessageId);
    }

    public Task<int> CreateGeneralTicketFromContactAsync(
        string subject, string description, string email, int communityId)
    {
        Calls.Add(nameof(CreateGeneralTicketFromContactAsync));
        CreateGeneralTicketFromContactCalls++;
        LastTicketSubject = subject;
        LastTicketDescription = description;
        LastTicketEmail = email;
        LastTicketCommunityId = communityId;
        return Task.FromResult(NextTicketId);
    }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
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

using Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class TicketRepository(ISqlUnitOfWork uow) : IRepository<Ticket, TicketId>
{
    public IUnitOfWork UnitOfWork => uow;

    public async Task<Ticket?> GetByIdAsync(TicketId id, CancellationToken cancellationToken = default)
    {
        var row = await uow.Connection.QuerySingleOrDefaultAsync<TicketRecord>(
            """
            SELECT Id, Subject, Category, Description, Priority, Status,
                   SubmitterEmail, SubmitterMemberId, AssignedTo,
                   ReportedAt, ResolvedAt, Summary, CommunityId
            FROM Tickets
            WHERE Id = @Id
            """,
            new { Id = id.Value });

        return row is null
            ? null
            : Ticket.Rehydrate(
                row.Id,
                row.Subject,
                (TicketCategory)row.Category,
                row.Description,
                (TicketPriority)row.Priority,
                (TicketStatus)row.Status,
                row.SubmitterEmail,
                row.SubmitterMemberId,
                row.AssignedTo,
                row.ReportedAt,
                row.ResolvedAt,
                row.Summary,
                row.CommunityId);
    }

    public async Task AddAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            """
            INSERT INTO Tickets
                (Subject, Category, Description, Priority, Status,
                 SubmitterEmail, SubmitterMemberId, AssignedTo,
                 ReportedAt, ResolvedAt, Summary, CommunityId)
            VALUES
                (@Subject, @Category, @Description, @Priority, @Status,
                 @SubmitterEmail, @SubmitterMemberId, @AssignedTo,
                 @ReportedAt, @ResolvedAt, @Summary, @CommunityId)
            RETURNING Id
            """,
            new
            {
                ticket.Subject,
                Category = (int)ticket.Category,
                ticket.Description,
                Priority = (int)ticket.Priority,
                Status = (int)ticket.Status,
                ticket.SubmitterEmail,
                ticket.SubmitterMemberId,
                ticket.AssignedTo,
                ticket.ReportedAt,
                ticket.ResolvedAt,
                ticket.Summary,
                ticket.CommunityId,
            });

        ticket.SetAssignedId(new TicketId(id));
    }

    public void Update(Ticket ticket)
    {
        uow.Connection.Execute(
            """
            UPDATE Tickets
            SET Subject = @Subject,
                Category = @Category,
                Description = @Description,
                Priority = @Priority,
                Status = @Status,
                SubmitterEmail = @SubmitterEmail,
                SubmitterMemberId = @SubmitterMemberId,
                AssignedTo = @AssignedTo,
                ReportedAt = @ReportedAt,
                ResolvedAt = @ResolvedAt,
                Summary = @Summary
            WHERE Id = @Id AND CommunityId = @CommunityId
            """,
            new
            {
                Id = ticket.Id.Value,
                ticket.Subject,
                Category = (int)ticket.Category,
                ticket.Description,
                Priority = (int)ticket.Priority,
                Status = (int)ticket.Status,
                ticket.SubmitterEmail,
                ticket.SubmitterMemberId,
                ticket.AssignedTo,
                ticket.ReportedAt,
                ticket.ResolvedAt,
                ticket.Summary,
                ticket.CommunityId,
            });
    }

    public void Delete(Ticket ticket)
    {
        uow.Connection.Execute(
            "DELETE FROM ContactMessages WHERE TicketId = @Id",
            new { Id = ticket.Id.Value });
        uow.Connection.Execute(
            "DELETE FROM Tickets WHERE Id = @Id AND CommunityId = @CommunityId",
            new { Id = ticket.Id.Value, ticket.CommunityId });
    }

    private sealed class TicketRecord
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public int Category { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Priority { get; set; }
        public int Status { get; set; }
        public string? SubmitterEmail { get; set; }
        public Guid? SubmitterMemberId { get; set; }
        public string? AssignedTo { get; set; }
        public DateTime ReportedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? Summary { get; set; }
        public int CommunityId { get; set; }
    }
}

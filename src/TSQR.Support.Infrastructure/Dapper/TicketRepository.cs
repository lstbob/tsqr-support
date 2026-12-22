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
                   ReportedAt, ResolvedAt, Summary, CommunityId,
                   xmin::text::bigint AS RowVersion
            FROM Tickets
            WHERE Id = @Id
              AND DeletedAt IS NULL
            """,
            new { Id = id.Value });

        if (row is null)
            return null;

        var ticket = Ticket.Rehydrate(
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

        ticket.SetRowVersion(row.RowVersion);
        return ticket;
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

        if (id <= 0)
            throw new InvalidOperationException("Failed to persist the support ticket.");

        ticket.SetAssignedId(new TicketId(id));
        ticket.SetRowVersion(await GetRowVersionAsync(id));
    }

    public void Update(Ticket ticket)
    {
        var newRowVersion = uow.Connection.ExecuteScalar<long>(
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
            WHERE Id = @Id
              AND CommunityId = @CommunityId
              AND DeletedAt IS NULL
              AND xmin::text::bigint = @RowVersion
            RETURNING xmin::text::bigint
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
                ticket.RowVersion,
            });

        if (newRowVersion == 0)
            throw new ConcurrencyConflictException("Tickets");

        foreach (var comment in ticket.PendingComments)
        {
            var commentId = uow.Connection.ExecuteScalar<int>(
                """
                INSERT INTO TicketComments (TicketId, AuthorMemberId, AuthorIsStaff, Body, CreatedAt)
                VALUES (@TicketId, @AuthorMemberId, @AuthorIsStaff, @Body, @CreatedAt)
                RETURNING Id
                """,
                new
                {
                    TicketId = ticket.Id.Value,
                    comment.AuthorMemberId,
                    comment.AuthorIsStaff,
                    comment.Body,
                    comment.CreatedAt,
                });
            comment.SetAssignedId(new CommentId(commentId));
        }

        ticket.ClearPendingComments();
        ticket.SetRowVersion(newRowVersion);
    }

    public void Delete(Ticket ticket)
    {
        var affectedRows = uow.Connection.Execute(
            """
            UPDATE Tickets
            SET DeletedAt = now(),
                DeletedBy = @DeletedBy
            WHERE Id = @Id
              AND CommunityId = @CommunityId
              AND DeletedAt IS NULL
              AND xmin::text::bigint = @RowVersion
            """,
            new
            {
                Id = ticket.Id.Value,
                ticket.CommunityId,
                ticket.RowVersion,
                DeletedBy = "system",
            });

        if (affectedRows == 0)
            throw new ConcurrencyConflictException("Tickets");
    }

    private Task<long> GetRowVersionAsync(int id) =>
        uow.Connection.ExecuteScalarAsync<long>(
            "SELECT xmin::text::bigint FROM Tickets WHERE Id = @Id",
            new { Id = id });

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
        public long RowVersion { get; set; }
    }
}

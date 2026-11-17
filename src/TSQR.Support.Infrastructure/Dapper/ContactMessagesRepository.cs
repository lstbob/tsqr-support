using Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class ContactMessagesRepository(ISqlUnitOfWork uow) : IContactMessagesRepository
{
    public async Task<int> AddAsync(
        string name,
        string email,
        string message,
        TicketId ticketId,
        CancellationToken cancellationToken = default)
    {
        var id = await uow.Connection.ExecuteScalarAsync<int>(
            """
            INSERT INTO ContactMessages (Name, Email, Message, ReceivedAt, TicketId)
            VALUES (@Name, @Email, @Message, now(), @TicketId)
            RETURNING Id
            """,
            new
            {
                Name = name,
                Email = email,
                Message = message,
                TicketId = ticketId.Value,
            });

        if (id <= 0)
            throw new InvalidOperationException("Failed to persist the contact message.");

        return id;
    }
}

namespace TSQR.Support.Domain;

public interface IContactMessagesRepository
{
    Task<int> AddAsync(
        string name,
        string email,
        string message,
        TicketId ticketId,
        CancellationToken cancellationToken = default);
}

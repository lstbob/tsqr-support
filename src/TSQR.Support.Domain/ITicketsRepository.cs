namespace TSQR.Support.Domain;

public interface ITicketsRepository
{
    Task<int> CreateTicketAsync(
        string subject,
        int category,
        string description,
        string? submitterEmail,
        Guid? submitterMemberId,
        string? assignedTo,
        int communityId);

    Task<bool> UpdateTicketStatusAsync(int id, int status, string? assignedTo, int communityId);

    Task<int> CreateContactMessageAsync(string name, string email, string message, int? linkedTicketId);

    Task<int> CreateGeneralTicketFromContactAsync(
        string subject,
        string description,
        string email,
        int communityId);
}
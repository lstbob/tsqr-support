using Dapper;

namespace TSQR.Support.Infrastructure.Dapper;

public sealed class TicketsRepository(ISqlUnitOfWork uow) : ITicketsRepository
{
    public async Task<int> CreateTicketAsync(string subject, int category, string description,
        string? submitterEmail, Guid? submitterMemberId, string? assignedTo, int communityId)
    {
        return await uow.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO Tickets
                (Subject, Category, Status, SubmitterEmail, SubmitterMemberId, AssignedTo, ReportedAt, Description, Summary, CommunityId)
              VALUES
                (@Subject, @Category, 1, @SubmitterEmail, @SubmitterMemberId, @AssignedTo, now(), @Description, NULL, @CommunityId)
              RETURNING Id",
            new
            {
                Subject = subject,
                Category = category,
                SubmitterEmail = (object?)submitterEmail ?? DBNull.Value,
                SubmitterMemberId = (object?)submitterMemberId ?? DBNull.Value,
                AssignedTo = (object?)assignedTo ?? DBNull.Value,
                Description = description,
                CommunityId = communityId,
            });
    }

    public async Task<bool> UpdateTicketStatusAsync(int id, int status, string? assignedTo, int communityId)
    {
        var affected = await uow.Connection.ExecuteAsync(
            @"UPDATE Tickets
                 SET Status = @Status,
                     AssignedTo = COALESCE(@AssignedTo, AssignedTo),
                     ResolvedAt = CASE WHEN @Status = 3 THEN now() ELSE ResolvedAt END
               WHERE Id = @Id AND CommunityId = @CommunityId",
            new
            {
                Id = id,
                Status = status,
                AssignedTo = (object?)assignedTo ?? DBNull.Value,
                CommunityId = communityId,
            });
        return affected > 0;
    }

    public async Task<int> CreateContactMessageAsync(string name, string email, string message, int? linkedTicketId)
    {
        return await uow.Connection.ExecuteScalarAsync<int>(
            @"INSERT INTO ContactMessages (Name, Email, Message, ReceivedAt, TicketId)
              VALUES (@Name, @Email, @Message, now(), @TicketId)
              RETURNING Id",
            new
            {
                Name = name,
                Email = email,
                Message = message,
                TicketId = (object?)linkedTicketId ?? DBNull.Value,
            });
    }

    public async Task<int> CreateGeneralTicketFromContactAsync(
        string subject, string description, string email, int communityId)
    {
        return await CreateTicketAsync(
            subject, (int)TicketCategory.GeneralInquiry, description, email, null, null, communityId);
    }
}
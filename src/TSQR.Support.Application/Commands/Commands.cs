using TSQR.Support.Domain;

namespace TSQR.Support.Application.Commands;

public record SubmitTicketCommand(string Subject, int Category, string Description, string? SubmitDate, string? SubmitterMemberId);

public sealed class SubmitTicketHandler(ITicketsRepository tickets, IUnitOfWork uow)
    : IInteractor<SubmitTicketCommand, Result<int>>
{
    public async Task<Result<int>> ExecuteAsync(SubmitTicketCommand cmd, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cmd.Subject))
            return new ValidationError("Subject", "Subject is required.");
        if (string.IsNullOrWhiteSpace(cmd.Description))
            return new ValidationError("Description", "Description is required.");
        if (!Enum.IsDefined(typeof(TicketCategory), cmd.Category))
            return new ValidationError("Category", "Unknown ticket category.");

        var id = await tickets.CreateTicketAsync(cmd.Subject.Trim(), cmd.Category, cmd.Description.Trim(),
            cmd.SubmitDate, cmd.SubmitterMemberId, null);
        await uow.SaveChangesAsync(ct);
        return id;
    }
}

public record UpdateTicketStatusCommand(int Id, int Status, string? AssignedTo);

public sealed class UpdateTicketStatusHandler(ITicketsRepository tickets, IUnitOfWork uow)
    : IInteractor<UpdateTicketStatusCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateTicketStatusCommand cmd, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(typeof(TicketStatus), cmd.Status))
            return new ValidationError("Status", "Unknown ticket status.");
        var ok = await tickets.UpdateTicketStatusAsync(cmd.Id, cmd.Status, cmd.AssignedTo);
        if (!ok)
            return new NotFoundError("TicketNotFound", "Ticket not found.");
        await uow.SaveChangesAsync(ct);
        return Result.Success();
    }
}

public record SubmitContactCommand(string Name, string Email, string Message);

public record ContactResult(int MessageId, int TicketId);

public sealed class SubmitContactHandler(ITicketsRepository tickets, IUnitOfWork uow)
    : IInteractor<SubmitContactCommand, Result<ContactResult>>
{
    public async Task<Result<ContactResult>> ExecuteAsync(SubmitContactCommand cmd, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cmd.Name))
            return new ValidationError("Name", "Name is required.");
        if (string.IsNullOrWhiteSpace(cmd.Email))
            return new ValidationError("Email", "Email is required.");
        if (string.IsNullOrWhiteSpace(cmd.Message))
            return new ValidationError("Message", "Message is required.");

        var subject = $"Contact from {cmd.Name}";
        var ticketId = await tickets.CreateGeneralTicketFromContactAsync(subject, cmd.Message.Trim(), cmd.Email.Trim());
        var messageId = await tickets.CreateContactMessageAsync(cmd.Name, cmd.Email, cmd.Message, ticketId);
        await uow.SaveChangesAsync(ct);
        return new ContactResult(messageId, ticketId);
    }
}
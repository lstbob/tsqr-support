using TSQR.Support.Domain;

namespace TSQR.Support.Application.Commands;

public record SubmitTicketCommand(
    string Subject,
    int Category,
    string Description,
    string? SubmitterEmail,
    Guid? SubmitterMemberId,
    int CommunityId,
    int Priority = (int)TicketPriority.Normal);

public sealed class SubmitTicketHandler(
    IRepository<Ticket, TicketId> tickets,
    IDomainEventDispatcher dispatcher) : IInteractor<SubmitTicketCommand, Result<int>>
{
    public async Task<Result<int>> ExecuteAsync(SubmitTicketCommand cmd, CancellationToken ct = default)
    {
        var createResult = Ticket.Create(
            cmd.Subject,
            (TicketCategory)cmd.Category,
            cmd.Description,
            (TicketPriority)cmd.Priority,
            cmd.SubmitterEmail,
            cmd.SubmitterMemberId,
            cmd.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var ticket = createResult.Value;
        await tickets.AddAsync(ticket, ct);
        var submitResult = ticket.Submit();
        if (submitResult.IsFailure)
            return submitResult.Error;
        await tickets.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(ticket, dispatcher, ct);
        return ticket.Id.Value;
    }
}

public record UpdateTicketStatusCommand(int Id, int Status, string? AssignedTo, int CommunityId, string? Actor);

public sealed class UpdateTicketStatusHandler(
    IRepository<Ticket, TicketId> tickets,
    IDomainEventDispatcher dispatcher) : IInteractor<UpdateTicketStatusCommand, Result>
{
    public async Task<Result> ExecuteAsync(UpdateTicketStatusCommand cmd, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(typeof(TicketStatus), cmd.Status))
            return new ValidationError("Status", "Unknown ticket status.");
        if (cmd.CommunityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");
        if (string.IsNullOrWhiteSpace(cmd.Actor))
            return new ValidationError("Actor", "Actor is required.");

        var ticket = await tickets.GetByIdAsync(new TicketId(cmd.Id), ct);
        if (ticket is null || ticket.CommunityId != cmd.CommunityId)
            return new NotFoundError("TicketNotFound", "Ticket not found.");

        var transition = ApplyTransition(ticket, (TicketStatus)cmd.Status, cmd.AssignedTo, cmd.Actor, DateTime.UtcNow);
        if (transition.IsFailure)
            return transition.Error;

        tickets.Update(ticket);
        await tickets.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(ticket, dispatcher, ct);
        return Result.Success();
    }

    private static Result ApplyTransition(Ticket ticket, TicketStatus target, string? assignedTo, string actor, DateTime at)
    {
        return target switch
        {
            TicketStatus.Open => Reopen(ticket, actor, at),
            TicketStatus.InProgress => MoveToInProgress(ticket, assignedTo, actor, at),
            TicketStatus.Resolved => Resolve(ticket, actor, at),
            TicketStatus.Closed => Close(ticket, actor, at),
            _ => new ValidationError("Status", "Unknown ticket status."),
        };
    }

    private static Result Reopen(Ticket ticket, string actor, DateTime at)
    {
        if (ticket.Status == TicketStatus.Open)
            return Result.Success();
        if (ticket.Status == TicketStatus.Closed)
            return new ValidationError("Status", "Closed tickets cannot be reopened.");
        if (ticket.Status == TicketStatus.Resolved)
            return ticket.Reopen(actor, at);
        return new ValidationError("Status", "Only a resolved ticket can be reopened.");
    }

    private static Result MoveToInProgress(Ticket ticket, string? assignedTo, string actor, DateTime at)
    {
        if (ticket.Status == TicketStatus.Closed)
            return new ValidationError("Status", "Closed tickets cannot be reopened.");

        if (ticket.Status == TicketStatus.Resolved)
        {
            var reopen = ticket.Reopen(actor, at);
            if (reopen.IsFailure)
                return reopen.Error;
        }

        return ticket.Assign(assignedTo, actor, at);
    }

    private static Result Resolve(Ticket ticket, string actor, DateTime at)
    {
        if (ticket.Status == TicketStatus.Resolved)
            return Result.Success();
        return ticket.Resolve(at, actor);
    }

    private static Result Close(Ticket ticket, string actor, DateTime at)
    {
        if (ticket.Status == TicketStatus.Closed)
            return Result.Success();
        return ticket.Close(actor, at);
    }
}

public record AddTicketCommentCommand(
    int TicketId,
    string Body,
    Guid AuthorMemberId,
    bool AuthorIsStaff,
    int CommunityId);

public sealed class AddTicketCommentHandler(
    IRepository<Ticket, TicketId> tickets,
    IDomainEventDispatcher dispatcher) : IInteractor<AddTicketCommentCommand, Result<int>>
{
    public async Task<Result<int>> ExecuteAsync(AddTicketCommentCommand cmd, CancellationToken ct = default)
    {
        var ticket = await tickets.GetByIdAsync(new TicketId(cmd.TicketId), ct);
        var author = new CommentAuthor(cmd.AuthorMemberId, cmd.AuthorIsStaff);
        if (ticket is null || ticket.CommunityId != cmd.CommunityId || !ticket.CanComment(author))
            return new NotFoundError("TicketNotFound", "Ticket not found.");

        var added = ticket.AddComment(author, cmd.Body);
        if (added.IsFailure)
            return added.Error;

        var comment = added.Value;
        tickets.Update(ticket);
        await tickets.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(ticket, dispatcher, ct);
        return comment.Id.Value;
    }
}

public record SubmitContactCommand(string Name, string Email, string Message, int CommunityId = 1);

public record ContactResult(int MessageId, int TicketId);

public sealed class SubmitContactHandler(
    IRepository<Ticket, TicketId> tickets,
    IContactMessagesRepository contactMessages,
    IDomainEventDispatcher dispatcher) : IInteractor<SubmitContactCommand, Result<ContactResult>>
{
    public async Task<Result<ContactResult>> ExecuteAsync(SubmitContactCommand cmd, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cmd.Name))
            return new ValidationError("Name", "Name is required.");
        if (string.IsNullOrWhiteSpace(cmd.Email))
            return new ValidationError("Email", "Email is required.");
        if (string.IsNullOrWhiteSpace(cmd.Message))
            return new ValidationError("Message", "Message is required.");

        var name = cmd.Name.Trim();
        var email = cmd.Email.Trim();
        var message = cmd.Message.Trim();

        var createResult = Ticket.Create(
            $"Contact from {name}",
            TicketCategory.GeneralInquiry,
            message,
            TicketPriority.Normal,
            email,
            submitterMemberId: null,
            cmd.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var ticket = createResult.Value;
        await tickets.AddAsync(ticket, ct);
        var submitResult = ticket.Submit();
        if (submitResult.IsFailure)
            return submitResult.Error;
        var messageId = await contactMessages.AddAsync(name, email, message, ticket.Id, ct);
        await tickets.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(ticket, dispatcher, ct);
        return new ContactResult(messageId, ticket.Id.Value);
    }
}

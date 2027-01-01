namespace TSQR.Support.Domain;

/// <summary>
/// Support ticket aggregate. Tickets move through
/// <see cref="TicketStatus.Open"/> → <see cref="TicketStatus.InProgress"/> →
/// <see cref="TicketStatus.Resolved"/> → <see cref="TicketStatus.Closed"/>.
/// A resolved ticket can be reopened; a closed ticket is terminal.
/// </summary>
public sealed class Ticket : Entity<TicketId>, IAggregateRoot
{
    public const int MaxSubjectLength = 500;
    public const int MaxSubmitterEmailLength = 200;
    public const int MaxAssignedToLength = 200;
    public const int MaxCommentLength = 2000;
    public const int MaxActorLength = 200;

    public string Subject { get; private set; }
    public TicketCategory Category { get; private set; }
    public string Description { get; private set; }
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public string? SubmitterEmail { get; private set; }
    public Guid? SubmitterMemberId { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTime ReportedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? Summary { get; private set; }
    public string? ResolvedBy { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTime? LastModifiedAt { get; private set; }
    public string? LastModifiedBy { get; private set; }
    public int CommunityId { get; private set; }

    private readonly List<Comment> _pendingComments = [];
    private readonly List<Attachment> _attachments = [];
    public IReadOnlyList<Attachment> Attachments => _attachments.AsReadOnly();


    private bool _submitted;

    public IReadOnlyList<Comment> PendingComments => _pendingComments;

    private Ticket(
        TicketId id,
        string subject,
        TicketCategory category,
        string description,
        TicketPriority priority,
        TicketStatus status,
        string? submitterEmail,
        Guid? submitterMemberId,
        string? assignedTo,
        DateTime reportedAt,
        DateTime? resolvedAt,
        string? summary,
        int communityId,
        bool submitted,
        string? resolvedBy = null,
        string? closedBy = null,
        DateTime? lastModifiedAt = null,
        string? lastModifiedBy = null) : base(id)
    {
        Subject = subject;
        Category = category;
        Description = description;
        Priority = priority;
        Status = status;
        SubmitterEmail = submitterEmail;
        SubmitterMemberId = submitterMemberId;
        AssignedTo = assignedTo;
        ReportedAt = reportedAt;
        ResolvedAt = resolvedAt;
        Summary = summary;
        CommunityId = communityId;
        _submitted = submitted;
        ResolvedBy = resolvedBy;
        ClosedBy = closedBy;
        LastModifiedAt = lastModifiedAt;
        LastModifiedBy = lastModifiedBy;
    }

    public static Result<Ticket> Create(
        string subject,
        TicketCategory category,
        string description,
        TicketPriority priority,
        string? submitterEmail,
        Guid? submitterMemberId,
        int communityId,
        DateTime? reportedAt = null)
    {
        if (string.IsNullOrWhiteSpace(subject))
            return new ValidationError("Subject", "Subject is required.");
        subject = subject.Trim();
        if (subject.Length > MaxSubjectLength)
            return new ValidationError("Subject", $"Subject cannot exceed {MaxSubjectLength} characters.");

        if (!Enum.IsDefined(category))
            return new ValidationError("Category", "Unknown ticket category.");

        if (string.IsNullOrWhiteSpace(description))
            return new ValidationError("Description", "Description is required.");
        description = description.Trim();

        if (!Enum.IsDefined(priority))
            return new ValidationError("Priority", "Unknown ticket priority.");

        if (submitterEmail is not null)
        {
            submitterEmail = submitterEmail.Trim();
            if (submitterEmail.Length == 0)
                submitterEmail = null;
            else if (submitterEmail.Length > MaxSubmitterEmailLength)
                return new ValidationError(
                    "SubmitterEmail",
                    $"Submitter email cannot exceed {MaxSubmitterEmailLength} characters.");
        }

        if (communityId <= 0)
            return new ValidationError("CommunityId", "Community is required.");

        var reported = reportedAt ?? DateTime.UtcNow;
        if (reported == default)
            return new ValidationError("ReportedAt", "Reported-at date is required.");

        var ticket = new Ticket(
            new TicketId(0),
            subject,
            category,
            description,
            priority,
            TicketStatus.Open,
            submitterEmail,
            submitterMemberId,
            assignedTo: null,
            reported,
            resolvedAt: null,
            summary: null,
            communityId,
            submitted: false);

        return ticket;
    }

    /// <summary>
    /// Marks a saved ticket as submitted and raises the created event. A ticket can only be submitted once.
    /// </summary>
    public Result Submit()
    {
        if (_submitted)
            return new ValidationError("Status", "Ticket has already been submitted.");
        if (Id.Value <= 0)
            return new ValidationError("Id", "Ticket must be saved before it is submitted.");
        if (Status != TicketStatus.Open)
            return new ValidationError("Status", "Only an open ticket can be submitted.");

        _submitted = true;
        AddDomainEvent(new TicketCreatedDomainEvent(Id, Subject, Priority, CommunityId));
        return Result.Success();
    }

    public Result Assign(string? assignedTo, string actor, DateTime? at = null)
    {
        if (Status is TicketStatus.Resolved or TicketStatus.Closed)
            return new ValidationError("Status", "Only open or in-progress tickets can be assigned.");
        var actorCheck = ValidateActor(actor);
        if (actorCheck.IsFailure)
            return actorCheck.Error;
        actor = actor.Trim();

        if (assignedTo is not null)
        {
            assignedTo = assignedTo.Trim();
            if (assignedTo.Length == 0)
                return new ValidationError("AssignedTo", "Assigned-to cannot be blank.");
            if (assignedTo.Length > MaxAssignedToLength)
                return new ValidationError(
                    "AssignedTo",
                    $"Assigned-to cannot exceed {MaxAssignedToLength} characters.");

            AssignedTo = assignedTo;
        }

        Status = TicketStatus.InProgress;
        Touch(actor, at);
        AddDomainEvent(new TicketAssignedDomainEvent(Id, AssignedTo, CommunityId));
        return Result.Success();
    }

    public Result Resolve(DateTime resolvedAt, string actor)
    {
        if (Status != TicketStatus.InProgress)
            return new ValidationError("Status", "Only an in-progress ticket can be resolved.");
        var actorCheck = ValidateActor(actor);
        if (actorCheck.IsFailure)
            return actorCheck.Error;
        actor = actor.Trim();
        if (resolvedAt == default)
            return new ValidationError("ResolvedAt", "Resolution time is required.");
        if (resolvedAt < ReportedAt)
            return new ValidationError("ResolvedAt", "Resolution time cannot precede the ticket report.");

        Status = TicketStatus.Resolved;
        ResolvedAt = resolvedAt;
        ResolvedBy = actor;
        Touch(actor, resolvedAt);
        AddDomainEvent(new TicketResolvedDomainEvent(Id, resolvedAt, CommunityId));
        return Result.Success();
    }

    public Result<Attachment> AddAttachment(
        string fileName,
        string contentType,
        long sizeBytes,
        ReadOnlySpan<byte> leadingBytes,
        DateTime? uploadedAt = null)
    {
        if (Status == TicketStatus.Closed)
            return new ValidationError("Status", "Closed tickets cannot receive attachments.");

        var created = Attachment.Create(
            fileName, contentType, sizeBytes, leadingBytes, uploadedAt ?? DateTime.UtcNow);
        if (created.IsFailure)
            return created;

        _attachments.Add(created.Value);
        return created;
    }

    public Result Reopen(string actor, DateTime? at = null)
    {
        if (Status == TicketStatus.Closed)
            return new ValidationError("Status", "Closed tickets cannot be reopened.");
        if (Status != TicketStatus.Resolved)
            return new ValidationError("Status", "Only a resolved ticket can be reopened.");
        var actorCheck = ValidateActor(actor);
        if (actorCheck.IsFailure)
            return actorCheck.Error;

        Status = TicketStatus.InProgress;
        ResolvedAt = null;
        ResolvedBy = null;
        Touch(actor.Trim(), at);
        AddDomainEvent(new TicketReopenedDomainEvent(Id, CommunityId));
        return Result.Success();
    }

    public Result Close(string actor, DateTime? at = null)
    {
        if (Status == TicketStatus.Closed)
            return new ValidationError("Status", "Ticket is already closed.");
        if (Status != TicketStatus.Resolved)
            return new ValidationError("Status", "Only a resolved ticket can be closed.");
        var actorCheck = ValidateActor(actor);
        if (actorCheck.IsFailure)
            return actorCheck.Error;
        actor = actor.Trim();

        Status = TicketStatus.Closed;
        ClosedBy = actor;
        Touch(actor, at);
        AddDomainEvent(new TicketClosedDomainEvent(Id, CommunityId));
        return Result.Success();
    }

    public bool CanComment(CommentAuthor author) =>
        author.IsStaff || (SubmitterMemberId is not null && author.MemberId == SubmitterMemberId);

    public Result<Comment> AddComment(CommentAuthor author, string body, DateTime? at = null)
    {
        if (!CanComment(author))
            return new ValidationError("Author", "Only the submitter or support staff can comment.");
        if (Status == TicketStatus.Closed)
            return new ValidationError("Status", "Closed tickets cannot be commented on.");
        if (string.IsNullOrWhiteSpace(body))
            return new ValidationError("Body", "Comment is required.");
        body = body.Trim();
        if (body.Length > MaxCommentLength)
            return new ValidationError("Body", $"Comment cannot exceed {MaxCommentLength} characters.");

        var comment = new Comment(author.MemberId, author.IsStaff, body, at ?? DateTime.UtcNow);
        _pendingComments.Add(comment);
        return comment;
    }

    private static Result ValidateActor(string? actor)
    {
        if (string.IsNullOrWhiteSpace(actor))
            return new ValidationError("Actor", "Actor is required.");
        if (actor.Trim().Length > MaxActorLength)
            return new ValidationError("Actor", $"Actor cannot exceed {MaxActorLength} characters.");
        return Result.Success();
    }

    private void Touch(string actor, DateTime? at)
    {
        LastModifiedBy = actor;
        LastModifiedAt = at ?? DateTime.UtcNow;
    }

    internal void ClearPendingComments() => _pendingComments.Clear();

    internal static Ticket Rehydrate(
        int id,
        string subject,
        TicketCategory category,
        string description,
        TicketPriority priority,
        TicketStatus status,
        string? submitterEmail,
        Guid? submitterMemberId,
        string? assignedTo,
        DateTime reportedAt,
        DateTime? resolvedAt,
        string? summary,
        int communityId,
        string? resolvedBy = null,
        string? closedBy = null,
        DateTime? lastModifiedAt = null,
        string? lastModifiedBy = null)
        => new(
            new TicketId(id),
            subject,
            category,
            description,
            priority,
            status,
            submitterEmail,
            submitterMemberId,
            assignedTo,
            reportedAt,
            resolvedAt,
            summary,
            communityId,
            submitted: true,
            resolvedBy,
            closedBy,
            lastModifiedAt,
            lastModifiedBy);
}

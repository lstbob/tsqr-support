using TSQR.Common.Errors;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class TicketAggregateTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ResolvedAt = ReportedAt.AddHours(2);

    [Fact]
    public void Create_ValidInput_RaisesNoEventAndIsNotSubmitted()
    {
        var memberId = Guid.NewGuid();

        var result = Ticket.Create(
            "  Printer is offline  ",
            TicketCategory.BugReport,
            "  The office printer cannot be reached.  ",
            TicketPriority.High,
            " user@example.com ",
            memberId,
            7,
            ReportedAt);

        Assert.True(result.IsSuccess);
        var ticket = result.Value;
        Assert.Equal(0, ticket.Id.Value);
        Assert.Equal("Printer is offline", ticket.Subject);
        Assert.Equal(TicketCategory.BugReport, ticket.Category);
        Assert.Equal("The office printer cannot be reached.", ticket.Description);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal("user@example.com", ticket.SubmitterEmail);
        Assert.Equal(memberId, ticket.SubmitterMemberId);
        Assert.Null(ticket.AssignedTo);
        Assert.Equal(ReportedAt, ticket.ReportedAt);
        Assert.Null(ticket.ResolvedAt);
        Assert.Equal(7, ticket.CommunityId);

        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Submit_AfterIdAssigned_RaisesCreatedEventWithTicketId()
    {
        var ticket = NewTicket();
        ticket.SetAssignedId(new TicketId(17));

        var result = ticket.Submit();

        Assert.True(result.IsSuccess);
        var domainEvent = Assert.IsType<TicketCreatedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal(new TicketId(17), domainEvent.TicketId);
        Assert.Equal("Subject", domainEvent.Subject);
        Assert.Equal(TicketPriority.Normal, domainEvent.Priority);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Submit_WithoutAssignedId_ReturnsValidationErrorAndNoEvent()
    {
        var ticket = NewTicket();

        var result = ticket.Submit();

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Id", error.Code);
        Assert.Empty(ticket.DomainEvents);
    }

    [Theory]
    [InlineData("", "Description", 1, 2, 1, "Subject")]
    [InlineData("Subject", "", 1, 2, 1, "Description")]
    [InlineData("Subject", "Description", 0, 2, 1, "Category")]
    [InlineData("Subject", "Description", 1, 0, 1, "Priority")]
    [InlineData("Subject", "Description", 1, 2, 0, "CommunityId")]
    public void Create_InvalidInput_ReturnsValidationError(
        string subject,
        string description,
        int category,
        int priority,
        int communityId,
        string expectedCode)
    {
        var result = Ticket.Create(
            subject,
            (TicketCategory)category,
            description,
            (TicketPriority)priority,
            submitterEmail: null,
            submitterMemberId: null,
            communityId,
            ReportedAt);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(expectedCode, error.Code);
    }

    [Fact]
    public void Create_MissingReportedAt_ReturnsValidationError()
    {
        var result = Ticket.Create(
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            submitterEmail: null,
            submitterMemberId: null,
            1,
            reportedAt: default(DateTime));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("ReportedAt", error.Code);
    }

    [Fact]
    public void Create_SubjectTooLong_ReturnsValidationError()
    {
        var result = Ticket.Create(
            new string('x', Ticket.MaxSubjectLength + 1),
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            submitterEmail: null,
            submitterMemberId: null,
            1,
            ReportedAt);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Subject", error.Code);
    }

    [Fact]
    public void Submit_SecondTime_ReturnsValidationError()
    {
        var ticket = NewTicket();
        ticket.SetAssignedId(new TicketId(17));
        Assert.True(ticket.Submit().IsSuccess);
        ticket.ClearDomainEvents();

        var result = ticket.Submit();

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Assign_FromOpen_MovesToInProgressAndRaisesEvent()
    {
        var ticket = OpenTicket();

        var result = ticket.Assign("  Ada  ", "staff-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal("Ada", ticket.AssignedTo);
        var domainEvent = Assert.IsType<TicketAssignedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal(17, domainEvent.TicketId.Value);
        Assert.Equal("Ada", domainEvent.AssignedTo);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Assign_WithoutAssignee_StartsProgress()
    {
        var ticket = OpenTicket();

        var result = ticket.Assign(null, "staff-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.AssignedTo);
    }

    [Fact]
    public void Assign_WhenResolved_ReturnsValidationError()
    {
        var ticket = ResolvedTicket();

        var result = ticket.Assign("Grace", "staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Assign_BlankAssignee_ReturnsValidationError()
    {
        var ticket = OpenTicket();

        var result = ticket.Assign("   ", "staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("AssignedTo", error.Code);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.AssignedTo);
    }

    [Fact]
    public void Resolve_FromInProgress_MovesToResolvedAndRaisesEvent()
    {
        var ticket = InProgressTicket();

        var result = ticket.Resolve(ResolvedAt, "staff-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Equal(ResolvedAt, ticket.ResolvedAt);
        var domainEvent = Assert.IsType<TicketResolvedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal(17, domainEvent.TicketId.Value);
        Assert.Equal(ResolvedAt, domainEvent.ResolvedAt);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Resolve_FromOpen_ReturnsValidationError()
    {
        var ticket = OpenTicket();

        var result = ticket.Resolve(ResolvedAt, "staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void Resolve_BeforeReportedAt_ReturnsValidationError()
    {
        var ticket = InProgressTicket();

        var result = ticket.Resolve(ReportedAt.AddMinutes(-1), "staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("ResolvedAt", error.Code);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void Reopen_FromResolved_MovesToInProgressAndRaisesEvent()
    {
        var ticket = ResolvedTicket();

        var result = ticket.Reopen("staff-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
        var domainEvent = Assert.IsType<TicketReopenedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal(17, domainEvent.TicketId.Value);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Reopen_FromClosed_ReturnsValidationError()
    {
        var ticket = ClosedTicket();

        var result = ticket.Reopen("staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.Closed, ticket.Status);
        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Close_FromResolved_MovesToClosedAndRaisesEvent()
    {
        var ticket = ResolvedTicket();

        var result = ticket.Close("staff-1");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.Closed, ticket.Status);
        var domainEvent = Assert.IsType<TicketClosedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal(17, domainEvent.TicketId.Value);
        Assert.Equal(3, domainEvent.CommunityId);
    }

    [Fact]
    public void Close_FromInProgress_ReturnsValidationError()
    {
        var ticket = InProgressTicket();

        var result = ticket.Close("staff-1");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void Rehydrate_RestoresPersistedStateWithoutDomainEvents()
    {
        var memberId = Guid.NewGuid();

        var ticket = Ticket.Rehydrate(
            9,
            "Subject",
            TicketCategory.FeatureRequest,
            "Description",
            TicketPriority.Urgent,
            TicketStatus.Closed,
            "user@example.com",
            memberId,
            "Backend Team",
            ReportedAt,
            ResolvedAt,
            "Summary",
            3);

        Assert.Equal(9, ticket.Id.Value);
        Assert.Equal("Subject", ticket.Subject);
        Assert.Equal(TicketCategory.FeatureRequest, ticket.Category);
        Assert.Equal("Description", ticket.Description);
        Assert.Equal(TicketPriority.Urgent, ticket.Priority);
        Assert.Equal(TicketStatus.Closed, ticket.Status);
        Assert.Equal("user@example.com", ticket.SubmitterEmail);
        Assert.Equal(memberId, ticket.SubmitterMemberId);
        Assert.Equal("Backend Team", ticket.AssignedTo);
        Assert.Equal(ReportedAt, ticket.ReportedAt);
        Assert.Equal(ResolvedAt, ticket.ResolvedAt);
        Assert.Equal("Summary", ticket.Summary);
        Assert.Equal(3, ticket.CommunityId);
        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Resolve_RecordsActorAsResolvedByAndLastModified()
    {
        var ticket = InProgressTicket();

        var result = ticket.Resolve(ResolvedAt, "staff-a");

        Assert.True(result.IsSuccess);
        Assert.Equal("staff-a", ticket.ResolvedBy);
        Assert.Equal("staff-a", ticket.LastModifiedBy);
        Assert.Equal(ResolvedAt, ticket.LastModifiedAt);
        Assert.Null(ticket.ClosedBy);
    }

    [Fact]
    public void Close_RecordsActorAsClosedByAndLastModified()
    {
        var ticket = InProgressTicket();
        Assert.True(ticket.Resolve(ResolvedAt, "staff-a").IsSuccess);
        var closedAt = ResolvedAt.AddHours(1);

        var result = ticket.Close("staff-b", closedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal("staff-b", ticket.ClosedBy);
        Assert.Equal("staff-a", ticket.ResolvedBy);
        Assert.Equal("staff-b", ticket.LastModifiedBy);
        Assert.Equal(closedAt, ticket.LastModifiedAt);
    }

    [Fact]
    public void Assign_RecordsLastModified()
    {
        var ticket = OpenTicket();
        var at = ReportedAt.AddMinutes(5);

        var result = ticket.Assign("Ada", "staff-a", at);

        Assert.True(result.IsSuccess);
        Assert.Equal("staff-a", ticket.LastModifiedBy);
        Assert.Equal(at, ticket.LastModifiedAt);
        Assert.Null(ticket.ResolvedBy);
        Assert.Null(ticket.ClosedBy);
    }

    [Fact]
    public void Assign_WithoutTime_UsesCurrentUtcTime()
    {
        var ticket = OpenTicket();
        var before = DateTime.UtcNow;

        Assert.True(ticket.Assign("Ada", "staff-a").IsSuccess);

        Assert.NotNull(ticket.LastModifiedAt);
        Assert.InRange(ticket.LastModifiedAt!.Value, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Reopen_ClearsResolvedByAndRecordsLastModified()
    {
        var ticket = ResolvedTicket();
        var at = ResolvedAt.AddHours(1);

        var result = ticket.Reopen("staff-b", at);

        Assert.True(result.IsSuccess);
        Assert.Null(ticket.ResolvedBy);
        Assert.Null(ticket.ResolvedAt);
        Assert.Equal("staff-b", ticket.LastModifiedBy);
        Assert.Equal(at, ticket.LastModifiedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("TOO_LONG")]
    public void Resolve_BlankOrTooLongActor_ReturnsActorErrorAndLeavesStateUnchanged(string? actor)
    {
        if (actor == "TOO_LONG")
            actor = new string('a', 201);
        var ticket = Ticket.Rehydrate(
            17,
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            TicketStatus.InProgress,
            "user@example.com",
            null,
            "Ada",
            ReportedAt,
            null,
            null,
            3);

        var result = ticket.Resolve(ResolvedAt, actor!);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Actor", error.Code);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
        Assert.Null(ticket.ResolvedBy);
        Assert.Null(ticket.LastModifiedBy);
        Assert.Null(ticket.LastModifiedAt);
        Assert.Empty(ticket.DomainEvents);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("TOO_LONG")]
    public void Close_BlankOrTooLongActor_ReturnsActorErrorAndLeavesStateUnchanged(string? actor)
    {
        if (actor == "TOO_LONG")
            actor = new string('a', 201);
        var ticket = ResolvedTicket();

        var result = ticket.Close(actor!);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Actor", error.Code);
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Null(ticket.ClosedBy);
        Assert.Equal("staff-1", ticket.LastModifiedBy);
        Assert.Empty(ticket.DomainEvents);
    }

    [Fact]
    public void Transition_ActorOf200Characters_IsAccepted()
    {
        var ticket = InProgressTicket();
        var actor = new string('a', 200);

        Assert.True(ticket.Resolve(ResolvedAt, actor).IsSuccess);

        Assert.Equal(actor, ticket.ResolvedBy);
    }

    [Fact]
    public void Transition_TrimsActor()
    {
        var ticket = InProgressTicket();

        Assert.True(ticket.Resolve(ResolvedAt, "  staff-a  ").IsSuccess);

        Assert.Equal("staff-a", ticket.ResolvedBy);
        Assert.Equal("staff-a", ticket.LastModifiedBy);
    }

    [Fact]
    public void Create_LeavesAuditFieldsEmpty()
    {
        var ticket = OpenTicket();

        Assert.Null(ticket.ResolvedBy);
        Assert.Null(ticket.ClosedBy);
        Assert.Null(ticket.LastModifiedAt);
        Assert.Null(ticket.LastModifiedBy);
    }

    [Fact]
    public void Rehydrate_RestoresAuditFields()
    {
        var modifiedAt = ResolvedAt.AddHours(3);

        var ticket = Ticket.Rehydrate(
            9,
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            TicketStatus.Closed,
            null,
            null,
            "Ada",
            ReportedAt,
            ResolvedAt,
            null,
            3,
            resolvedBy: "staff-a",
            closedBy: "staff-b",
            lastModifiedAt: modifiedAt,
            lastModifiedBy: "staff-b");

        Assert.Equal("staff-a", ticket.ResolvedBy);
        Assert.Equal("staff-b", ticket.ClosedBy);
        Assert.Equal(modifiedAt, ticket.LastModifiedAt);
        Assert.Equal("staff-b", ticket.LastModifiedBy);
    }

    private static Ticket OpenTicket()
    {
        var ticket = NewTicket();
        ticket.SetAssignedId(new TicketId(17));
        Assert.True(ticket.Submit().IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket NewTicket()
    {
        var result = Ticket.Create(
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            "user@example.com",
            submitterMemberId: null,
            3,
            ReportedAt);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static Ticket InProgressTicket()
    {
        var ticket = OpenTicket();
        Assert.True(ticket.Assign("Ada", "staff-1").IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket ResolvedTicket()
    {
        var ticket = InProgressTicket();
        Assert.True(ticket.Resolve(ResolvedAt, "staff-1").IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket ClosedTicket()
    {
        var ticket = ResolvedTicket();
        Assert.True(ticket.Close("staff-1").IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }
}

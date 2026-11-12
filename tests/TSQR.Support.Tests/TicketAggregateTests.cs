using TSQR.Common.Errors;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class TicketAggregateTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ResolvedAt = ReportedAt.AddHours(2);

    [Fact]
    public void Create_ValidInput_StartsOpenAndRaisesCreatedEvent()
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

        var domainEvent = Assert.IsType<TicketCreatedDomainEvent>(Assert.Single(ticket.DomainEvents));
        Assert.Equal("Printer is offline", domainEvent.Subject);
        Assert.Equal(TicketPriority.High, domainEvent.Priority);
        Assert.Equal(7, domainEvent.CommunityId);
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
        var ticket = OpenTicket();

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

        var result = ticket.Assign("  Ada  ");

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

        var result = ticket.Assign(null);

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.AssignedTo);
    }

    [Fact]
    public void Assign_WhenResolved_ReturnsValidationError()
    {
        var ticket = ResolvedTicket();

        var result = ticket.Assign("Grace");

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

        var result = ticket.Assign("   ");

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

        var result = ticket.Resolve(ResolvedAt);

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

        var result = ticket.Resolve(ResolvedAt);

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

        var result = ticket.Resolve(ReportedAt.AddMinutes(-1));

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("ResolvedAt", error.Code);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
    }

    [Fact]
    public void Reopen_FromResolved_MovesToInProgressAndRaisesEvent()
    {
        var ticket = ResolvedTicket();

        var result = ticket.Reopen();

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

        var result = ticket.Reopen();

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

        var result = ticket.Close();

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

        var result = ticket.Close();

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

    private static Ticket OpenTicket()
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
        var ticket = result.Value;
        ticket.SetAssignedId(new TicketId(17));
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket InProgressTicket()
    {
        var ticket = OpenTicket();
        Assert.True(ticket.Assign("Ada").IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket ResolvedTicket()
    {
        var ticket = InProgressTicket();
        Assert.True(ticket.Resolve(ResolvedAt).IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }

    private static Ticket ClosedTicket()
    {
        var ticket = ResolvedTicket();
        Assert.True(ticket.Close().IsSuccess);
        ticket.ClearDomainEvents();
        return ticket;
    }
}

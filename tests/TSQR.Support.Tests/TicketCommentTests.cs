using TSQR.Common.Errors;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class TicketCommentTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Staff = Guid.NewGuid();

    [Fact]
    public void The_submitter_adds_a_comment_to_their_ticket()
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), "  Any news on this?  ");

        Assert.True(result.IsSuccess);
        var comment = Assert.Single(ticket.PendingComments);
        Assert.Equal("Any news on this?", comment.Body);
        Assert.Equal(Alice, comment.AuthorMemberId);
        Assert.False(comment.AuthorIsStaff);
        Assert.NotEqual(default, comment.CreatedAt);
    }

    [Fact]
    public void Support_staff_add_a_comment_to_a_ticket_they_did_not_submit()
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Staff, true), "We are looking into it");

        Assert.True(result.IsSuccess);
        var comment = Assert.Single(ticket.PendingComments);
        Assert.Equal(Staff, comment.AuthorMemberId);
        Assert.True(comment.AuthorIsStaff);
    }

    [Fact]
    public void A_member_who_is_not_the_submitter_cannot_comment()
    {
        var ticket = NewTicket(Alice);
        var author = new CommentAuthor(Bob, false);

        var result = ticket.AddComment(author, "Me too");

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.False(ticket.CanComment(author));
        Assert.Empty(ticket.PendingComments);
    }

    [Fact]
    public void A_ticket_without_a_submitter_accepts_only_staff()
    {
        var ticket = NewTicket(null);

        var member = ticket.AddComment(new CommentAuthor(Bob, false), "Hello");
        var staff = ticket.AddComment(new CommentAuthor(Staff, true), "Hello");

        Assert.True(member.IsFailure);
        Assert.True(staff.IsSuccess);
        Assert.Single(ticket.PendingComments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\n ")]
    public void An_empty_or_blank_comment_is_rejected(string body)
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), body);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(ticket.PendingComments);
    }

    [Fact]
    public void A_comment_of_exactly_2000_characters_is_accepted()
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), new string('a', 2000));

        Assert.Equal(2000, Ticket.MaxCommentLength);
        Assert.True(result.IsSuccess);
        Assert.Single(ticket.PendingComments);
    }

    [Fact]
    public void A_comment_of_2000_characters_surrounded_by_spaces_is_accepted()
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), "  " + new string('a', 2000) + "  ");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void A_comment_of_2001_characters_is_rejected()
    {
        var ticket = NewTicket(Alice);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), new string('a', 2001));

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(ticket.PendingComments);
    }

    [Fact]
    public void A_closed_ticket_takes_no_comments()
    {
        var ticket = NewTicket(Alice);
        Assert.True(ticket.Assign("Ada", "staff-1").IsSuccess);
        Assert.True(ticket.Resolve(ReportedAt.AddHours(1), "staff-1").IsSuccess);
        Assert.True(ticket.Close("staff-1").IsSuccess);

        var result = ticket.AddComment(new CommentAuthor(Alice, false), "One more thing");

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("Status", error.Code);
        Assert.Empty(ticket.PendingComments);
    }

    [Fact]
    public void Adding_a_comment_does_not_change_the_ticket()
    {
        var ticket = NewTicket(Alice);
        Assert.True(ticket.Assign("Backend Team", "staff-1").IsSuccess);
        ticket.ClearDomainEvents();

        var result = ticket.AddComment(new CommentAuthor(Alice, false), "Any news on this?");

        Assert.True(result.IsSuccess);
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal("Backend Team", ticket.AssignedTo);
        Assert.Null(ticket.ResolvedAt);
        Assert.Empty(ticket.DomainEvents);
    }

    private static Ticket NewTicket(Guid? submitter)
    {
        var result = Ticket.Create(
            "Subject",
            TicketCategory.BugReport,
            "Description",
            TicketPriority.Normal,
            "user@example.com",
            submitter,
            3,
            ReportedAt);
        Assert.True(result.IsSuccess);
        var ticket = result.Value;
        ticket.SetAssignedId(new TicketId(17));
        ticket.ClearDomainEvents();
        return ticket;
    }
}

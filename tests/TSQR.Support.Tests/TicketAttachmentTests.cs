using System.Text.RegularExpressions;
using TSQR.Common.Errors;
using TSQR.Common.Results;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class TicketAttachmentTests
{
    private static readonly DateTime ReportedAt = new(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime UploadedAt = ReportedAt.AddHours(1);

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];
    private static readonly byte[] Gif = "GIF89a\0\0"u8.ToArray();
    private static readonly byte[] Pdf = "%PDF-1.7"u8.ToArray();
    private static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0];

    [Fact]
    public void AddAttachment_ValidPng_AppendsAttachmentWithFields()
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("  screenshot.png  ", "image/png", 2048, Png, UploadedAt);

        Assert.True(result.IsSuccess);
        var attachment = Assert.Single(ticket.Attachments);
        Assert.Same(attachment, result.Value);
        Assert.Equal("screenshot.png", attachment.FileName);
        Assert.Equal("image/png", attachment.ContentType);
        Assert.Equal(2048, attachment.SizeBytes);
        Assert.Equal(UploadedAt, attachment.UploadedAt);
        Assert.Matches("^[0-9a-f]{32}$", attachment.StorageKey);
    }

    [Fact]
    public void AddAttachment_UpperCaseContentType_IsNormalised()
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("scan.pdf", "APPLICATION/PDF", 100, Pdf, UploadedAt);

        Assert.True(result.IsSuccess);
        Assert.Equal("application/pdf", result.Value.ContentType);
    }

    [Fact]
    public void AddAttachment_StorageKeysAreLowercaseHexAndUnique()
    {
        var ticket = OpenTicket();

        Assert.True(ticket.AddAttachment("a.png", "image/png", 10, Png, UploadedAt).IsSuccess);
        Assert.True(ticket.AddAttachment("b.gif", "image/gif", 10, Gif, UploadedAt).IsSuccess);

        Assert.Equal(2, ticket.Attachments.Count);
        Assert.All(ticket.Attachments, a => Assert.Matches(new Regex("^[0-9a-f]{32}$"), a.StorageKey));
        Assert.NotEqual(ticket.Attachments[0].StorageKey, ticket.Attachments[1].StorageKey);
    }

    [Fact]
    public void AddAttachment_SizeAtLimit_IsAccepted()
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("photo.jpg", "image/jpeg", 10485760, Jpeg, UploadedAt);

        Assert.True(result.IsSuccess);
        Assert.Single(ticket.Attachments);
    }

    [Theory]
    [InlineData(10485761L)]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void AddAttachment_SizeAboveLimitOrZero_ReturnsSizeError(long size)
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("photo.jpg", "image/jpeg", size, Jpeg, UploadedAt);

        AssertRejected(result, "Size");
        Assert.Empty(ticket.Attachments);
    }

    [Theory]
    [InlineData("page.html", "text/html")]
    [InlineData("setup.exe", "application/x-msdownload")]
    [InlineData("a.png", "")]
    public void AddAttachment_DisallowedContentType_ReturnsContentTypeError(string name, string type)
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment(name, type, 100, Png, UploadedAt);

        AssertRejected(result, "ContentType");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_ExtensionDoesNotMatchType_ReturnsContentTypeError()
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("invoice.exe", "image/png", 100, Png, UploadedAt);

        AssertRejected(result, "ContentType");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_MagicBytesDoNotMatchType_ReturnsContentError()
    {
        var ticket = OpenTicket();

        AssertRejected(ticket.AddAttachment("logo.png", "image/png", 100, Exe, UploadedAt), "Content");
        AssertRejected(ticket.AddAttachment("logo.png", "image/png", 100, Pdf, UploadedAt), "Content");
        AssertRejected(ticket.AddAttachment("doc.pdf", "application/pdf", 100, Exe, UploadedAt), "Content");
        Assert.Empty(ticket.Attachments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../secret.png")]
    [InlineData("folder\\shot.png")]
    [InlineData("a/b.png")]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("line\nbreak.png")]
    public void AddAttachment_InvalidFileName_ReturnsFileNameError(string name)
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment(name, "image/png", 100, Png, UploadedAt);

        AssertRejected(result, "FileName");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_NameOf256Characters_ReturnsFileNameError()
    {
        var ticket = OpenTicket();
        var name = new string('a', 252) + ".png";

        AssertRejected(ticket.AddAttachment(name, "image/png", 100, Png, UploadedAt), "FileName");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_NameOf255Characters_IsAccepted()
    {
        var ticket = OpenTicket();
        var name = new string('a', 251) + ".png";

        Assert.True(ticket.AddAttachment(name, "image/png", 100, Png, UploadedAt).IsSuccess);
    }

    [Fact]
    public void AddAttachment_ClosedTicket_ReturnsStatusError()
    {
        var ticket = ClosedTicket();

        var result = ticket.AddAttachment("screenshot.png", "image/png", 2048, Png, UploadedAt);

        AssertRejected(result, "Status");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_ResolvedTicket_IsAccepted()
    {
        var ticket = OpenTicket();
        Assert.True(ticket.Assign("Ada", "staff-1").IsSuccess);
        Assert.True(ticket.Resolve(ReportedAt.AddHours(2), "staff-1").IsSuccess);

        var result = ticket.AddAttachment("screenshot.png", "image/png", 2048, Png, UploadedAt);

        Assert.True(result.IsSuccess);
        Assert.Single(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_DefaultUploadedAt_ReturnsUploadedAtError()
    {
        var ticket = OpenTicket();

        var result = ticket.AddAttachment("screenshot.png", "image/png", 2048, Png, default(DateTime));

        AssertRejected(result, "UploadedAt");
        Assert.Empty(ticket.Attachments);
    }

    [Fact]
    public void AddAttachment_Rejected_LeavesAttachmentsEmpty()
    {
        var ticket = OpenTicket();

        Assert.True(ticket.AddAttachment("a.png", "image/png", 0, Png, UploadedAt).IsFailure);
        Assert.True(ticket.AddAttachment("a.png", "image/png", 10, Exe, UploadedAt).IsFailure);
        Assert.True(ticket.AddAttachment("", "image/png", 10, Png, UploadedAt).IsFailure);

        Assert.Empty(ticket.Attachments);
    }

    private static void AssertRejected(Result<Attachment> result, string code)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(code, error.Code);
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
        return result.Value;
    }

    private static Ticket ClosedTicket()
    {
        var ticket = OpenTicket();
        Assert.True(ticket.Assign("Ada", "staff-1").IsSuccess);
        Assert.True(ticket.Resolve(ReportedAt.AddHours(2), "staff-1").IsSuccess);
        Assert.True(ticket.Close("staff-1").IsSuccess);
        return ticket;
    }
}

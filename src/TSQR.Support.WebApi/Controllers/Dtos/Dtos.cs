using System.ComponentModel.DataAnnotations;

namespace TSQR.Support.WebApi.Controllers.Dtos;

public record ErrorResponse(string Code, string Message);

public record SubmitTicketRequest(
    [Required] string Subject,
    [Range(1, 4)] int Category,
    [Required] string Description,
    [Range(1, 4)] int? Priority = null);

public record UpdateTicketStatusRequest(
    [Range(1, 4)] int Status,
    string? AssignedTo);

public record AddTicketCommentRequest([Required] string Body);

public record SubmitContactRequest(
    [Required] string Name,
    [Required, EmailAddress] string Email,
    [Required] string Message,
    int? CommunityId = null);

public record CreateIncidentRequest(
    DateTime? OccurredOn,
    [Required, StringLength(200)] string ServiceName,
    [Range(0, int.MaxValue)] int DurationMinutes,
    [Required] string Description,
    [Required, StringLength(200)] string AssignedTeam);

public record UpdateIncidentFindingsRequest(
    [Required] string Findings);

public record ResolveIncidentRequest(
    DateTime? ResolvedAt);

public record SubmitTicketResponse(int Id, string Status);
public record AddTicketCommentResponse(int Id);
public record SubmitContactResponse(int MessageId, int TicketId);
public record CreateIncidentResponse(int Id);
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.Common.Errors;
using TSQR.Common.Interactors;
using TSQR.Common.Results;
using TSQR.Support.Application.Commands;
using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;
using TSQR.Support.WebApi.Controllers.Dtos;
using TSQR.Support.WebApi.Security;

namespace TSQR.Support.WebApi.Controllers;

internal static class CommunityResults
{
    public static ObjectResult Required() =>
        new(new ErrorResponse("CommunityRequired", "A community_id claim is required."))
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
}

internal static class SupportAuthorization
{
    public static async Task<bool> CanManageSupportAsync(
        this IAuthorizationService authorization,
        ClaimsPrincipal user) =>
        (await authorization.AuthorizeAsync(user, Permissions.SupportManage)).Succeeded;
}

[ApiController]
[Route("api/apps")]
[AllowAnonymous]
public sealed class AppsController(IInteractor<ListAppsQuery, IReadOnlyList<AppDto>> list) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<AppDto>> List(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await list.ExecuteAsync(new ListAppsQuery(page, pageSize), ct);
}

[ApiController]
[Route("api/uptime")]
[AllowAnonymous]
public sealed class UptimeController(
    IInteractor<ListServiceStatusesQuery, IReadOnlyList<ServiceStatusDto>> listStatuses,
    IInteractor<ListIncidentsQuery, IReadOnlyList<IncidentDto>> listIncidents,
    IAuthorizationService authorization,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("services")]
    public async Task<IReadOnlyList<ServiceStatusDto>> Services(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await listStatuses.ExecuteAsync(new ListServiceStatusesQuery(page, pageSize), ct);

    [HttpGet("incidents")]
    public async Task<IActionResult> Incidents(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        if (currentUser.CommunityId is not { } communityId)
            return Ok(Array.Empty<PublicIncidentDto>());

        var incidents = await listIncidents.ExecuteAsync(
            new ListIncidentsQuery(communityId, page, pageSize),
            ct);

        if (await authorization.CanManageSupportAsync(User))
            return Ok(incidents);

        return Ok(incidents.Select(PublicIncidentDto.From).ToList());
    }
}

[ApiController]
[Route("api/incidents")]
[Authorize(Policy = Permissions.SupportManage)]
public sealed class IncidentsController(
    IInteractor<CreateIncidentCommand, Result<int>> create,
    IInteractor<EscalateIncidentCommand, Result> escalate,
    IInteractor<UpdateIncidentFindingsCommand, Result> updateFindings,
    IInteractor<ResolveIncidentCommand, Result> resolve,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateIncidentRequest req, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await create.ExecuteAsync(
            new CreateIncidentCommand(
                req.OccurredOn ?? DateTime.UtcNow,
                req.ServiceName,
                req.DurationMinutes,
                req.Description,
                req.AssignedTeam,
                communityId),
            ct);
        return result.IsSuccess
            ? Ok(new CreateIncidentResponse(result.Value))
            : ToError(result.Error);
    }

    [HttpPatch("{id:int}/escalate")]
    public async Task<IActionResult> Escalate(int id, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await escalate.ExecuteAsync(
            new EscalateIncidentCommand(id, communityId), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    [HttpPatch("{id:int}/findings")]
    public async Task<IActionResult> UpdateFindings(
        int id,
        UpdateIncidentFindingsRequest req,
        CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await updateFindings.ExecuteAsync(
            new UpdateIncidentFindingsCommand(id, req.Findings, communityId), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    [HttpPatch("{id:int}/resolve")]
    public async Task<IActionResult> Resolve(
        int id,
        ResolveIncidentRequest req,
        CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await resolve.ExecuteAsync(
            new ResolveIncidentCommand(
                id,
                req.ResolvedAt ?? DateTime.UtcNow,
                communityId),
            ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    private IActionResult ToError(Error err) => err switch
    {
        NotFoundError e => NotFound(new ErrorResponse(e.Code, e.Message)),
        _ => BadRequest(new ErrorResponse(err.Code, err.Message)),
    };
}

[ApiController]
[Route("api/tickets")]
public sealed class TicketsController(
    IInteractor<SubmitTicketCommand, Result<int>> submit,
    IInteractor<ListTicketsQuery, IReadOnlyList<TicketListItemDto>> list,
    IInteractor<GetTicketQuery, Result<TicketDetailDto>> get,
    IInteractor<UpdateTicketStatusCommand, Result> update,
    IInteractor<AddTicketCommentCommand, Result<int>> addComment,
    IInteractor<ListTicketCommentsQuery, Result<IReadOnlyList<TicketCommentDto>>> listComments,
    IAuthorizationService authorization,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketListItemDto>>> List(
        [FromQuery] int? status,
        [FromQuery] bool recent = false,
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var tickets = await list.ExecuteAsync(
            new ListTicketsQuery(status, recent, communityId, await ReaderAsync(), page, pageSize),
            ct);
        return Ok(tickets);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TicketDetailDto>> Get(int id, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await get.ExecuteAsync(new GetTicketQuery(id, communityId, await ReaderAsync()), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));
    }

    [HttpPost]
    public async Task<IActionResult> Submit(SubmitTicketRequest req, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await submit.ExecuteAsync(
            new SubmitTicketCommand(
                req.Subject,
                req.Category,
                req.Description,
                currentUser.Email,
                currentUser.UserId,
                communityId,
                req.Priority ?? (int)TicketPriority.Normal),
            ct);
        return result.IsSuccess
            ? Ok(new SubmitTicketResponse(result.Value, "Open"))
            : ToError(result.Error);
    }

    [HttpPatch("{id}")]
    [Authorize(Policy = Permissions.SupportManage)]
    public async Task<IActionResult> Update(int id, UpdateTicketStatusRequest req, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var result = await update.ExecuteAsync(
            new UpdateTicketStatusCommand(id, req.Status, req.AssignedTo, communityId, currentUser.UserId?.ToString()), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    [HttpPost("{id}/comments")]
    public async Task<IActionResult> AddComment(int id, AddTicketCommentRequest req, CancellationToken ct)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();
        if (currentUser.UserId is not { } memberId)
            return NotFound(new ErrorResponse("TicketNotFound", "Ticket not found."));

        var result = await addComment.ExecuteAsync(
            new AddTicketCommentCommand(id, req.Body, memberId, await authorization.CanManageSupportAsync(User), communityId),
            ct);
        return result.IsSuccess ? Ok(new AddTicketCommentResponse(result.Value)) : ToError(result.Error);
    }

    [HttpGet("{id}/comments")]
    public async Task<IActionResult> ListComments(
        int id,
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
    {
        if (currentUser.CommunityId is not { } communityId)
            return CommunityResults.Required();

        var reader = await ReaderAsync();
        var ticket = await get.ExecuteAsync(new GetTicketQuery(id, communityId, reader), ct);
        if (ticket.IsFailure)
            return ToError(ticket.Error);

        var result = await listComments.ExecuteAsync(
            new ListTicketCommentsQuery(id, communityId, reader, page, pageSize), ct);
        return result.IsSuccess ? Ok(result.Value) : ToError(result.Error);
    }

    private async Task<TicketReader> ReaderAsync() =>
        new(currentUser.UserId, await authorization.CanManageSupportAsync(User));

    private IActionResult ToError(Error err) => err switch
    {
        NotFoundError e => NotFound(new ErrorResponse(e.Code, e.Message)),
        _ => BadRequest(new ErrorResponse(err.Code, err.Message)),
    };
}

[ApiController]
[Route("api/contact")]
[AllowAnonymous]
public sealed class ContactController(
    IInteractor<SubmitContactCommand, Result<ContactResult>> submit,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(SubmitContactRequest req, CancellationToken ct)
    {
        var communityId = currentUser.CommunityId ?? (req.CommunityId > 0 ? req.CommunityId : null);
        if (communityId is not { } id)
            return CommunityResults.Required();

        var result = await submit.ExecuteAsync(
            new SubmitContactCommand(req.Name, req.Email, req.Message, id), ct);
        return result.IsSuccess
            ? Ok(new SubmitContactResponse(result.Value.MessageId, result.Value.TicketId))
            : BadRequest(new ErrorResponse(result.Error.Code, result.Error.Message));
    }
}

[ApiController]
[Route("api/team")]
[AllowAnonymous]
public sealed class TeamController(IInteractor<ListTeamQuery, IReadOnlyList<TeamMemberDto>> list) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<TeamMemberDto>> List(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await list.ExecuteAsync(new ListTeamQuery(page, pageSize), ct);
}

[ApiController]
[Route("api/content")]
[AllowAnonymous]
public sealed class ContentController(IInteractor<GetAboutContentQuery, IReadOnlyList<AboutContentDto>> getAbout)
    : ControllerBase
{
    [HttpGet("about-us")]
    public async Task<IReadOnlyList<AboutContentDto>> AboutUs(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await getAbout.ExecuteAsync(new GetAboutContentQuery(page, pageSize), ct);
}

[ApiController]
[Route("api/support")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok", service = "tsqr-support", time = DateTime.UtcNow });
}
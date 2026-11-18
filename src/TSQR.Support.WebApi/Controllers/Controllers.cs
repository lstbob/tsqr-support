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
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet("services")]
    public async Task<IReadOnlyList<ServiceStatusDto>> Services(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await listStatuses.ExecuteAsync(new ListServiceStatusesQuery(page, pageSize), ct);

    [HttpGet("incidents")]
    public async Task<IReadOnlyList<IncidentDto>> Incidents(
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await listIncidents.ExecuteAsync(
            new ListIncidentsQuery(currentUser.CommunityId, page, pageSize),
            ct);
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
        var result = await create.ExecuteAsync(
            new CreateIncidentCommand(
                req.OccurredOn ?? DateTime.UtcNow,
                req.ServiceName,
                req.DurationMinutes,
                req.Description,
                req.AssignedTeam,
                currentUser.CommunityId),
            ct);
        return result.IsSuccess
            ? Ok(new CreateIncidentResponse(result.Value))
            : ToError(result.Error);
    }

    [HttpPatch("{id:int}/escalate")]
    public async Task<IActionResult> Escalate(int id, CancellationToken ct)
    {
        var result = await escalate.ExecuteAsync(
            new EscalateIncidentCommand(id, currentUser.CommunityId), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    [HttpPatch("{id:int}/findings")]
    public async Task<IActionResult> UpdateFindings(
        int id,
        UpdateIncidentFindingsRequest req,
        CancellationToken ct)
    {
        var result = await updateFindings.ExecuteAsync(
            new UpdateIncidentFindingsCommand(id, req.Findings, currentUser.CommunityId), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

    [HttpPatch("{id:int}/resolve")]
    public async Task<IActionResult> Resolve(
        int id,
        ResolveIncidentRequest req,
        CancellationToken ct)
    {
        var result = await resolve.ExecuteAsync(
            new ResolveIncidentCommand(
                id,
                req.ResolvedAt ?? DateTime.UtcNow,
                currentUser.CommunityId),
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
    ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IReadOnlyList<TicketListItemDto>> List(
        [FromQuery] int? status,
        [FromQuery] bool recent = false,
        [FromQuery] int page = Pagination.DefaultPage,
        [FromQuery] int pageSize = Pagination.DefaultPageSize,
        CancellationToken ct = default)
        => await list.ExecuteAsync(
            new ListTicketsQuery(status, recent, currentUser.CommunityId, page, pageSize),
            ct);

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<TicketDetailDto>> Get(int id, CancellationToken ct)
    {
        var result = await get.ExecuteAsync(new GetTicketQuery(id, currentUser.CommunityId), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));
    }

    [HttpPost]
    public async Task<IActionResult> Submit(SubmitTicketRequest req, CancellationToken ct)
    {
        var result = await submit.ExecuteAsync(
            new SubmitTicketCommand(
                req.Subject,
                req.Category,
                req.Description,
                currentUser.Email,
                currentUser.UserId,
                currentUser.CommunityId,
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
        var result = await update.ExecuteAsync(
            new UpdateTicketStatusCommand(id, req.Status, req.AssignedTo, currentUser.CommunityId), ct);
        return result.IsSuccess ? Ok() : ToError(result.Error);
    }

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
        var result = await submit.ExecuteAsync(
            new SubmitContactCommand(req.Name, req.Email, req.Message, currentUser.CommunityId), ct);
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
using Microsoft.Extensions.DependencyInjection;
using TSQR.Support.Application.Commands;
using TSQR.Support.Application.Queries;

namespace TSQR.Support.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSupportApplication(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<SubmitTicketCommand, Result<int>>, SubmitTicketHandler>();
        services.AddScoped<IInteractor<UpdateTicketStatusCommand, Result>, UpdateTicketStatusHandler>();
        services.AddScoped<IInteractor<AddTicketCommentCommand, Result<int>>, AddTicketCommentHandler>();
        services.AddScoped<IInteractor<SubmitContactCommand, Result<ContactResult>>, SubmitContactHandler>();
        services.AddScoped<IInteractor<CreateIncidentCommand, Result<int>>, CreateIncidentHandler>();
        services.AddScoped<IInteractor<EscalateIncidentCommand, Result>, EscalateIncidentHandler>();
        services.AddScoped<IInteractor<UpdateIncidentFindingsCommand, Result>, UpdateIncidentFindingsHandler>();
        services.AddScoped<IInteractor<ResolveIncidentCommand, Result>, ResolveIncidentHandler>();

        services.AddScoped<IInteractor<ListAppsQuery, IReadOnlyList<AppDto>>, ListAppsHandler>();
        services.AddScoped<IInteractor<ListServiceStatusesQuery, IReadOnlyList<ServiceStatusDto>>, ListServiceStatusesHandler>();
        services.AddScoped<IInteractor<ListIncidentsQuery, IReadOnlyList<IncidentDto>>, ListIncidentsHandler>();
        services.AddScoped<IInteractor<ListTicketsQuery, IReadOnlyList<TicketListItemDto>>, ListTicketsHandler>();
        services.AddScoped<IInteractor<GetTicketQuery, Result<TicketDetailDto>>, GetTicketHandler>();
        services.AddScoped<IInteractor<ListTicketCommentsQuery, Result<IReadOnlyList<TicketCommentDto>>>, ListTicketCommentsHandler>();
        services.AddScoped<IInteractor<ListTeamQuery, IReadOnlyList<TeamMemberDto>>, ListTeamHandler>();
        services.AddScoped<IInteractor<GetAboutContentQuery, IReadOnlyList<AboutContentDto>>, GetAboutContentHandler>();
        return services;
    }
}
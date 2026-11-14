using TSQR.Common.Events;
using TSQR.Common.WebApi;
using TSQR.Support.Application;
using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Dapper;
using TSQR.Support.WebApi.Notifications;
using TSQR.Support.WebApi.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddTsqrApiDefaults(options =>
{
    options.ServiceName = "tsqr-support";
    options.ConfigureAuthorization = authorization =>
    {
        // Support staff may resolve, reassign, or otherwise update tickets.
        // Community scoping is enforced separately in the repository queries.
        authorization.AddPolicy("SupportStaff", policy =>
            policy.RequireRole("Admin", "LocationCoordinator"));
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddSupportApplication();

builder.Services.AddScoped<IRepository<Ticket, TicketId>, TicketRepository>();
builder.Services.AddScoped<IContactMessagesRepository, ContactMessagesRepository>();
builder.Services.AddScoped<IIncidentRepository, IncidentRepository>();
builder.Services.AddScoped<ISupportQueries, SupportQueries>();

builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<IncidentEscalatedDomainEvent>,
    IncidentEscalatedNotificationHandler>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<IncidentResolvedDomainEvent>,
    IncidentResolvedNotificationHandler>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<TicketCreatedDomainEvent>,
    TicketEventNotificationHandler<TicketCreatedDomainEvent>>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<TicketAssignedDomainEvent>,
    TicketEventNotificationHandler<TicketAssignedDomainEvent>>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<TicketResolvedDomainEvent>,
    TicketEventNotificationHandler<TicketResolvedDomainEvent>>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<TicketReopenedDomainEvent>,
    TicketEventNotificationHandler<TicketReopenedDomainEvent>>();
builder.Services.AddScoped<
    IPostCommitDomainEventHandler<TicketClosedDomainEvent>,
    TicketEventNotificationHandler<TicketClosedDomainEvent>>();

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<ISqlUnitOfWork>(_ => new DapperUnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ISqlUnitOfWork>());

var app = builder.Build();

app.UseTsqrApiDefaults();
app.Run();

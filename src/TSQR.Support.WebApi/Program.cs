using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TSQR.Common.Events;
using TSQR.Support.Application;
using TSQR.Support.Domain;
using TSQR.Support.Infrastructure.Dapper;
using TSQR.Support.WebApi.Controllers.Dtos;
using TSQR.Support.WebApi.Middleware;
using TSQR.Support.WebApi.Notifications;
using TSQR.Support.WebApi.Security;

var builder = WebApplication.CreateBuilder(args);

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("JWT Key not configured.");
var jwtIssuer = jwtSection["Issuer"] ?? "tsqr-autheo";
var jwtAudience = jwtSection["Audience"] ?? "tsqr-services";

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero,
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // Support staff may resolve, reassign, or otherwise update tickets.
    // Community scoping is enforced separately in the repository queries.
    options.AddPolicy("SupportStaff", policy =>
        policy.RequireRole("Admin", "LocationCoordinator"));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder
    .Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var firstError = ctx.ModelState.FirstOrDefault(kvp => kvp.Value?.Errors.Count > 0);
            var error = firstError.Value?.Errors.FirstOrDefault();
            var code = firstError.Key;
            var message = error?.ErrorMessage ?? "Validation failed.";
            return new BadRequestObjectResult(new ErrorResponse(code, message));
        };
    });

builder.Services.AddOpenApi();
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

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
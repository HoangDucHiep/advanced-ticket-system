using Microsoft.AspNetCore.HttpOverrides;

using TicketSystem.Api;
using TicketSystem.Booking;
using TicketSystem.IdentityAccess;
using TicketSystem.Inventory;
using TicketSystem.Payment;
using TicketSystem.Scheduling;
using TicketSystem.Shared.Infrastructure.Configuration;
using TicketSystem.Shared.Infrastructure.Observability;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Shared.Infrastructure.Web;
using TicketSystem.Ticketing;

var builder = WebApplication.CreateBuilder(args);

// Development: local secrets live in the .env at the root of the repository, next to docker-compose.yml (B11).
builder.Configuration.AddDotEnvFile(builder.Environment);

var postgres = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "No ConnectionStrings:Postgres found. Set ConnectionStrings__Postgres in the .env at the root of the repository.");
var redis = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("No ConnectionStrings:Redis found. It is set in appsettings.json; override it with ConnectionStrings__Redis.");


builder.Services.AddApiLogging(builder.Configuration);

builder.Services.AddUnitOfWork(postgres);

// IdentityAccess first: the seed command runs the module seeders in registration order, and the demo data of
// Scheduling belongs to an account that Identity seeds.
builder.Services
    .AddIdentityAccessModule(builder.Configuration)
    .AddSchedulingModule(builder.Configuration)
    .AddInventoryModule(builder.Configuration)
    .AddBookingModule(builder.Configuration)
    .AddPaymentModule(builder.Configuration)
    .AddTicketingModule(builder.Configuration);

builder.Services.AddControllers().AddApiJson();

builder.Services.AddJwtAuthentication();

if (builder.Configuration.GetValue<bool>(ModuleMigrations.MigrateOnStartupKey))
{
    // Development and tests only (B14): everywhere else migrations run with the "migrate" command.
    builder.Services.AddMigrateOnStartup();
}

builder.Services.AddApiErrorHandling();
builder.Services.AddApiDocs();
builder.Services.AddSingleton(TimeProvider.System);

// Behind Caddy on the internal Docker network: trust its X-Forwarded-* headers so the app sees the
// client IP and the original https scheme. The API port is never published outside that network.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddHealthChecks()
    .AddNpgSql(postgres, tags: [ObservabilityExtensions.ReadyTag], timeout: TimeSpan.FromSeconds(3))
    .AddRedis(redis, tags: [ObservabilityExtensions.ReadyTag], timeout: TimeSpan.FromSeconds(3));

var app = builder.Build();

if (await HostCommands.TryRunAsync(app, args) is { } exitCode)
{
    return exitCode;
}

app.UseForwardedHeaders();
app.UseApiObservability();
app.UseApiErrorHandling();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapApiDocs();
app.MapHealthEndpoints();

app.Run();
return 0;

public partial class Program;

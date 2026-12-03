using System.Reflection;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using Serilog.Core;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Infrastructure.Configuration;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Testing.Auth;
using TicketSystem.Testing.Sample;

using TicketSystem.Testing.Stripe;

namespace TicketSystem.Testing;

/// <summary>
/// Boots the real host (<c>Program</c>) for tests (B18). Connection strings come from the containers, the clock is
/// <see cref="Time"/>, the Identity role contract is <see cref="RoleProvider"/>, log events are captured in <see cref="Sink"/>.
/// Call the <c>With...</c> methods and set the init properties before the first <c>CreateClient()</c>: the host is
/// built lazily, once.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Placeholder Postgres connection string for tests that never touch the database.</summary>
    public const string OfflinePostgres = "Host=localhost;Database=unused;Username=unused;Password=unused";

    /// <summary>Placeholder Redis connection string for tests that never touch Redis.</summary>
    public const string OfflineRedis = "localhost:6379,abortConnect=false";

    /// <summary>The webhook signing secret every test host is configured with; <see cref="StripeTestSigner"/> signs with it.</summary>
    public const string StripeWebhookSecret = "whsec_test_secret";

    /// <summary>Placeholder Stripe secret key for hosts that never call Stripe (the options must still validate on start).</summary>
    public const string StripeDummySecretKey = "sk_test_dummy";

    private readonly string _postgres;
    private readonly string _redis;
    private readonly List<Assembly> _applicationParts = [];
    private readonly List<Action<IServiceCollection>> _serviceOverrides = [];
    private bool _sampleModule;

    /// <summary>Initializes a host that uses the containers of <paramref name="containers"/>.</summary>
    public ApiFactory(ContainersFixture containers)
        : this(containers.PostgresConnectionString, containers.RedisConnectionString)
    {
    }

    /// <summary>Initializes a host with explicit connection strings (for example a dead port, to simulate an outage).</summary>
    public ApiFactory(string postgres, string redis)
    {
        _postgres = postgres;
        _redis = redis;
        Tokens = new TestTokens(RoleProvider);
    }

    /// <summary>Gets or initializes the host environment name.</summary>
    public string EnvironmentName { get; init; } = "Development";

    /// <summary>Gets or initializes extra configuration, applied last (for example a broken <c>Jwt:Issuer</c>).</summary>
    public IReadOnlyDictionary<string, string> Settings { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or initializes the value of <c>Concurrency:UnsafeVariant</c>. Only this test-side factory ever sets the
    /// flag; production code never reads it. See <see cref="UnsafeVariants"/>.
    /// </summary>
    public string? UnsafeVariant { get; init; }

    /// <summary>
    /// Gets or initializes whether the host applies every module migration before it serves requests (B14). Off by
    /// default: factories without a database never connect. Needs a reachable Postgres, so use it with the containers.
    /// </summary>
    public bool MigrateOnStartup { get; init; }

    /// <summary>
    /// Gets or initializes whether the host keeps the real <see cref="IUserRoleProvider"/> (reads <c>identity.users</c>)
    /// instead of <see cref="RoleProvider"/>. Needs a database with the identity schema.
    /// </summary>
    public bool UseRealRoleProvider { get; init; }

    /// <summary>Gets or initializes whether the host keeps its production <see cref="TimeProvider"/> instead of <see cref="Time"/>.</summary>
    public bool UseSystemClock { get; init; }

    /// <summary>Gets the clock the host uses. Advance it or set it to move the host's time.</summary>
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);

    /// <summary>Gets the fake role contract of the Identity module (unused when <see cref="UseRealRoleProvider"/> is set).</summary>
    public FakeUserRoleProvider RoleProvider { get; } = new();

    /// <summary>Gets the token helper bound to <see cref="RoleProvider"/>.</summary>
    public TestTokens Tokens { get; }

    /// <summary>Gets the sink that receives every log event of the host, rendered as production JSON.</summary>
    public CapturingSink Sink { get; } = new();

    /// <summary>Loads the controllers of <paramref name="assembly"/> (test-only controllers).</summary>
    public ApiFactory WithApplicationPart(Assembly assembly)
    {
        _applicationParts.Add(assembly);
        return this;
    }

    /// <summary>Adds the test-only sample module (seats and audit) to the host: its controller, handlers and DbContexts.</summary>
    public ApiFactory WithSampleModule()
    {
        _sampleModule = true;
        return this;
    }

    /// <summary>
    /// Runs <paramref name="configure"/> inside <c>ConfigureTestServices</c>, after every other replacement, so a test can
    /// put a service of its own (for example a wrong implementation, a negative control) over the production one.
    /// </summary>
    public ApiFactory WithServices(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _serviceOverrides.Add(configure);
        return this;
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);

        // Tests must not depend on the machine: in Development the host also reads the developer's user-secrets and
        // the .env of the repository (connection strings, Seed:Password...), which would leak into the test host.
        // Drop both sources. The Stripe test key is the one exception, set below on purpose (StripeTestKey).
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            foreach (var source in configuration.Sources
                         .Where(source => source is DotEnvConfigurationSource
                             || (source is JsonConfigurationSource json && json.Path == "secrets.json"))
                         .ToList())
            {
                configuration.Sources.Remove(source);
            }
        });

        builder.UseSetting("ConnectionStrings:Postgres", _postgres);
        builder.UseSetting("ConnectionStrings:Redis", _redis);

        var settings = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = TestJwt.Issuer,
            ["Jwt:Audience"] = TestJwt.Audience,
            ["Jwt:SigningKey"] = TestJwt.SigningKey,
            ["Stripe:SecretKey"] = StripeTestKey.Value ?? StripeDummySecretKey,
            ["Stripe:WebhookSecret"] = StripeWebhookSecret,
        };
        if (UnsafeVariant is not null)
        {
            settings[UnsafeVariants.SettingName] = UnsafeVariant;
        }

        settings[ModuleMigrations.MigrateOnStartupKey] = MigrateOnStartup ? "true" : "false";

        foreach (var (key, value) in Settings)
        {
            settings[key] = value;
        }

        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        // ConfigureTestServices runs after the host's own registrations, so these replace the production ones.
        builder.ConfigureTestServices(services =>
        {
            if (!UseSystemClock)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Time);
            }

            if (!UseRealRoleProvider)
            {
                services.AddSingleton<IUserRoleProvider>(RoleProvider);
            }

            services.AddSingleton<ILogEventSink>(Sink);

            var mvc = services.AddControllers();
            foreach (var assembly in _applicationParts)
            {
                mvc.AddApplicationPart(assembly);
            }

            if (_sampleModule)
            {
                services.AddSampleModule();
                mvc.AddApplicationPart(typeof(SampleModules).Assembly);
            }

            foreach (var configure in _serviceOverrides)
            {
                configure(services);
            }
        });
    }
}

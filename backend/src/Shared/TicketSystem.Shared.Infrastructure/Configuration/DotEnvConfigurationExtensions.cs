using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.Hosting;

namespace TicketSystem.Shared.Infrastructure.Configuration;

/// <summary>Plugs the <c>.env</c> file of the repository into the configuration of the API (B11).</summary>
public static class DotEnvConfigurationExtensions
{
    /// <summary>
    /// Development only: adds the pairs of the nearest <c>.env</c> (see <see cref="DotEnvFile.Find"/>) as a
    /// configuration source. Keys follow the .NET environment-variable convention, so <c>Stripe__SecretKey</c> becomes
    /// <c>Stripe:SecretKey</c>. The source goes right before the environment variables, so the order is
    /// <c>appsettings</c> &lt; user-secrets &lt; <c>.env</c> &lt; environment variables &lt; command line: a real
    /// environment variable (CI, a one-off override) still wins. Anywhere else nothing happens: production gets its
    /// secrets from the environment of the container, never from a file in the image.
    /// </summary>
    public static IConfigurationBuilder AddDotEnvFile(
        this IConfigurationBuilder configuration, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            return configuration;
        }

        var path = DotEnvFile.Find(environment.ContentRootPath);
        if (path is null)
        {
            return configuration;
        }

        var values = DotEnvFile.Read(path).ToDictionary(
            pair => pair.Key.Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal),
            pair => (string?)pair.Value,
            StringComparer.OrdinalIgnoreCase);

        var source = new DotEnvConfigurationSource(values);
        var environmentVariables = configuration.Sources
            .Select((s, index) => (Source: s, Index: index))
            .FirstOrDefault(entry => entry.Source is EnvironmentVariablesConfigurationSource);

        if (environmentVariables.Source is null)
        {
            configuration.Add(source);
        }
        else
        {
            configuration.Sources.Insert(environmentVariables.Index, source);
        }

        return configuration;
    }
}

/// <summary>
/// The values of a <c>.env</c> file. A type of its own so that the test host can find and remove it: tests must not
/// depend on the secrets of the machine they run on.
/// </summary>
public sealed class DotEnvConfigurationSource(IDictionary<string, string?> values) : IConfigurationSource
{
    /// <inheritdoc />
    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new MemoryConfigurationProvider(new MemoryConfigurationSource { InitialData = values });
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

using Shouldly;

using TicketSystem.Shared.Infrastructure.Configuration;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>B11: the <c>.env</c> of the repository as the one source of local secrets.</summary>
public sealed class DotEnvConfigurationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("dotenv-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Read_skips_comments_and_blank_lines_and_strips_one_pair_of_quotes()
    {
        var path = WriteEnv(
            "# a comment",
            "",
            "PLAIN=value",
            "  SPACED  =  padded  ",
            "DOUBLE=\"quoted value\"",
            "SINGLE='single'",
            "CONNECTION=Host=localhost;Password=a=b",
            "NO_SEPARATOR",
            "=no key",
            "TWICE=first",
            "TWICE=second");

        var values = DotEnvFile.Read(path);

        values["PLAIN"].ShouldBe("value");
        values["SPACED"].ShouldBe("padded");
        values["DOUBLE"].ShouldBe("quoted value");
        values["SINGLE"].ShouldBe("single");
        values["CONNECTION"].ShouldBe("Host=localhost;Password=a=b");
        values["TWICE"].ShouldBe("second");
        values.ShouldNotContainKey("NO_SEPARATOR");
        values.Count.ShouldBe(6);
    }

    [Fact]
    public void Find_walks_up_to_the_nearest_env_file()
    {
        var path = WriteEnv("A=1");
        var deep = Directory.CreateDirectory(Path.Combine(_root, "backend", "src", "Host")).FullName;

        DotEnvFile.Find(deep).ShouldBe(path);
    }

    [Fact]
    public void Development_reads_env_keys_with_double_underscore_as_sections()
    {
        WriteEnv("Stripe__SecretKey=sk_test_from_file", "ConnectionStrings__Postgres=Host=db");

        var configuration = Build(Environments.Development);

        configuration["Stripe:SecretKey"].ShouldBe("sk_test_from_file");
        configuration.GetConnectionString("Postgres").ShouldBe("Host=db");
    }

    [Fact]
    public void Env_file_wins_over_earlier_sources_and_loses_to_environment_variables()
    {
        var section = $"DotEnvTest{Guid.NewGuid():N}";
        WriteEnv($"{section}__FromAppSettings=file", $"{section}__FromEnvironment=file");
        System.Environment.SetEnvironmentVariable($"{section}__FromEnvironment", "environment");
        try
        {
            var builder = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [$"{section}:FromAppSettings"] = "appsettings" })
                .AddEnvironmentVariables();
            builder.AddDotEnvFile(Environment(Environments.Development));
            var configuration = builder.Build();

            configuration[$"{section}:FromAppSettings"].ShouldBe("file");
            configuration[$"{section}:FromEnvironment"].ShouldBe("environment");
            builder.Sources[1].ShouldBeOfType<DotEnvConfigurationSource>("the .env source goes right before the environment variables");
        }
        finally
        {
            System.Environment.SetEnvironmentVariable($"{section}__FromEnvironment", null);
        }
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Other_environments_never_read_the_file(string environmentName)
    {
        WriteEnv("Stripe__SecretKey=sk_test_from_file");

        var configuration = Build(environmentName);

        configuration["Stripe:SecretKey"].ShouldBeNull();
    }

    private IConfigurationRoot Build(string environmentName)
    {
        var builder = new ConfigurationBuilder();
        builder.AddDotEnvFile(Environment(environmentName));
        return builder.Build();
    }

    private string WriteEnv(params string[] lines)
    {
        var path = Path.Combine(_root, DotEnvFile.FileName);
        File.WriteAllLines(path, lines);
        return path;
    }

    private TestEnvironment Environment(string name) => new(name, _root);

    private sealed class TestEnvironment(string name, string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Tests";

        public string ContentRootPath { get; set; } = contentRoot;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

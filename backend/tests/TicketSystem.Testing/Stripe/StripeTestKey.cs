using TicketSystem.Shared.Infrastructure.Configuration;

namespace TicketSystem.Testing.Stripe;

/// <summary>
/// The Stripe test-mode secret key of the machine, for the tests that call the real Stripe API. Read from the
/// environment variable <c>Stripe__SecretKey</c> (CI), else from the same key in the <c>.env</c> at the root of the
/// repository (a developer's machine, B11). Only a <c>sk_test_</c> key counts: a live key or the placeholder of
/// <c>.env.example</c> is treated as missing, so the tests are skipped rather than run against real money.
/// </summary>
public static class StripeTestKey
{
    /// <summary>Name of the setting, as an environment variable and as a key of <c>.env</c>.</summary>
    public const string Name = "Stripe__SecretKey";

    private const string Placeholder = "sk_test_replace_me";

    private static readonly Lazy<string?> Cached = new(Load);

    /// <summary>Gets the key, or <c>null</c> when this machine has no usable test key.</summary>
    public static string? Value => Cached.Value;

    private static string? Load()
    {
        var key = Environment.GetEnvironmentVariable(Name);
        if (string.IsNullOrWhiteSpace(key) && DotEnvFile.Find(AppContext.BaseDirectory) is { } path)
        {
            DotEnvFile.Read(path).TryGetValue(Name, out key);
        }

        return key is not null
               && key.StartsWith("sk_test_", StringComparison.Ordinal)
               && key != Placeholder
            ? key
            : null;
    }
}

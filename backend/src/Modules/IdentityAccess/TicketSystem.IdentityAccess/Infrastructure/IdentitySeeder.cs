using System.ComponentModel.DataAnnotations;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.IdentityAccess.Infrastructure;

/// <summary>Settings of the seed command. The password comes from the .env of the repository (Development) or the environment, never from a file in git.</summary>
internal sealed class SeedOptions
{
    public const string SectionName = "Seed";

    [Required, MinLength(10)]
    public string Password { get; init; } = string.Empty;
}

/// <summary>
/// Creates one account per role, all with the password <c>Seed:Password</c>. It goes through the domain
/// (<see cref="User.Provision"/>) and the repository, so seeded users obey the same invariants as real ones.
/// A user whose email already exists is left alone, which makes the command idempotent.
/// </summary>
internal sealed class IdentitySeeder(
    IServiceScopeFactory scopes, IOptions<SeedOptions> options, TimeProvider time, ILogger<IdentitySeeder> logger)
    : IModuleSeeder
{
    private static readonly SeedAccount[] Accounts =
    [
        new("customer@ticket.local", Role.Customer),
        new("manager@ticket.local", Role.TheaterManager),
        new("gate@ticket.local", Role.GateStaff),
        new("admin@ticket.local", Role.Administrator),
    ];

    public async Task SeedAsync(CancellationToken ct)
    {
        var password = options.Value.Password; // throws OptionsValidationException when missing or shorter than 10

        foreach (var account in Accounts)
        {
            var address = account.Email;
            // One scope, so one unit of work and one transaction, per account.
            await using var scope = scopes.CreateAsyncScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var hasher = scope.ServiceProvider.GetRequiredService<ICredentialHasher>();

            var email = Email.Create(address).Value;
            await unitOfWork.BeginAsync(ct);
            if (await users.EmailExistsAsync(email, ct))
            {
                Report(address, "already exists");
                continue;
            }

            users.Add(User.Provision(email, hasher.Hash(password), account.Role, time.GetUtcNow()));
            var saved = await users.SaveChangesAsync(ct);
            if (saved.IsFailure)
            {
                Report(address, "was created by someone else meanwhile");
                continue;
            }

            await unitOfWork.CommitAsync(ct);
            Report(address, $"created with role {account.Role}");
        }
    }

    private void Report(string email, string outcome)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Seed user {Email}: {Outcome}", email, outcome);
        }
    }

    private sealed record SeedAccount(string Email, Role Role);
}

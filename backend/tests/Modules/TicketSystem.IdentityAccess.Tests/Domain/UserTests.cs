using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.IdentityAccess.Domain.Users;

namespace TicketSystem.IdentityAccess.Tests.Domain;

/// <summary>The <see cref="User"/> aggregate (INV-04): a registration is a Customer; every user has one role.</summary>
public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly Email Alice = Email.Create("alice@example.com").Value;

    [Fact]
    public void Register_makes_a_customer_at_role_version_1()
    {
        var user = User.Register(Alice, "hash", Now);

        user.Email.ShouldBe(Alice);
        user.PasswordHash.ShouldBe("hash");
        user.Role.ShouldBe(Role.Customer);
        user.RoleVersion.ShouldBe(1);
        user.CreatedAt.ShouldBe(Now);
        user.Id.Value.Version.ShouldBe(7); // UUIDv7 (C-08)
    }

    [Fact]
    public void Provision_starts_at_the_given_role_without_a_role_change()
    {
        var user = User.Provision(Alice, "hash", Role.Administrator, Now);

        user.Role.ShouldBe(Role.Administrator);
        user.RoleVersion.ShouldBe(1);
    }

    [Fact]
    public void Register_raises_one_UserRegistered_event_that_is_dequeued_once()
    {
        var user = User.Register(Alice, "hash", Now);

        var events = user.DequeueDomainEvents();

        var raised = events.ShouldHaveSingleItem().ShouldBeOfType<UserRegisteredDomainEvent>();
        raised.UserId.ShouldBe(user.Id);
        raised.Email.ShouldBe("alice@example.com");
        raised.OccurredAt.ShouldBe(Now);
        user.DequeueDomainEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Role_names_are_exactly_the_public_Roles_constants() =>
        Enum.GetNames<Role>().ShouldBe(Roles.All);
}

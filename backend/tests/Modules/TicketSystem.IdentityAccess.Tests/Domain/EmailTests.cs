using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Tests.Domain;

/// <summary>The <see cref="Email"/> value object (B5, B9): it normalizes, and it never holds a bad address.</summary>
public sealed class EmailTests
{
    [Theory]
    [InlineData("alice@example.com", "alice@example.com")]
    [InlineData("  Alice@Example.COM  ", "alice@example.com")]
    [InlineData("first.last+tag@sub.example.org", "first.last+tag@sub.example.org")]
    public void Create_trims_and_lower_cases(string raw, string expected)
    {
        var email = Email.Create(raw);

        email.IsSuccess.ShouldBeTrue();
        email.Value.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("plainaddress")]
    [InlineData("a@")]
    [InlineData("@example.com")]
    [InlineData("a b@example.com")]
    [InlineData("Alice <alice@example.com>")]
    public void Create_rejects_a_bad_address_with_a_validation_error(string? raw)
    {
        var email = Email.Create(raw);

        email.IsFailure.ShouldBeTrue();
        email.Error.Code.ShouldBe("VALIDATION_FAILED");
        email.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_rejects_an_address_longer_than_254_characters() =>
        Email.Create(new string('a', 250) + "@example.com").IsFailure.ShouldBeTrue();

    [Fact]
    public void Two_spellings_of_one_address_are_equal() =>
        Email.Create("ALICE@example.com").Value.ShouldBe(Email.Create(" alice@EXAMPLE.com").Value);
}

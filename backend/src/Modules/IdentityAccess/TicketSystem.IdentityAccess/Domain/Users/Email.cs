using System.Net.Mail;

using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>An email address, trimmed and lower-case, so two spellings of one address are equal.</summary>
internal sealed record Email : ValueObject
{
    private const int MaxLength = 254;

    private Email(string value) => Value = value;

    /// <summary>Gets the normalized address.</summary>
    public string Value { get; }

    /// <summary>Normalizes and validates <paramref name="raw"/>; a bad address comes back as a validation error.</summary>
    public static Result<Email> Create(string? raw)
    {
        var value = raw?.Trim().ToLowerInvariant();
        return value is { Length: > 0 and <= MaxLength } && IsAddress(value)
            ? new Email(value)
            : UserErrors.EmailInvalid;
    }

    /// <summary>Rebuilds an address read from the database, which was validated when it was written.</summary>
    internal static Email FromDatabase(string value) => new(value);

    /// <inheritdoc />
    public override string ToString() => Value;

    // MailAddress also accepts "Name <a@b.com>"; requiring the parsed address to equal the input rejects that.
    private static bool IsAddress(string value) =>
        MailAddress.TryCreate(value, out var address) && address.Address == value;
}

using System.Text.RegularExpressions;

using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Testing.Sample.Seats.Domain;

/// <summary>The printed name of a seat: a row letter and a number, such as <c>A1</c> or <c>K12</c>.</summary>
public sealed partial record SeatLabel : ValueObject
{
    private SeatLabel(string value) => Value = value;

    /// <summary>Gets the normalized (upper-case) label.</summary>
    public string Value { get; }

    /// <summary>Validates and normalizes <paramref name="raw"/>; a bad label comes back as a validation error.</summary>
    public static Result<SeatLabel> Create(string? raw)
    {
        var value = raw?.Trim().ToUpperInvariant();
        return value is not null && Pattern().IsMatch(value)
            ? new SeatLabel(value)
            : SeatErrors.InvalidLabel;
    }

    /// <summary>Rebuilds a label read from the database, which was validated when it was written.</summary>
    internal static SeatLabel FromDatabase(string value) => new(value);

    /// <inheritdoc />
    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z][0-9]{1,2}$")]
    private static partial Regex Pattern();
}

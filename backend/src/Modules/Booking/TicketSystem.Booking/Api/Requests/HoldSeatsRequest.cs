using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Booking.Api.Requests;

/// <summary>
/// Body of the hold: the seats to hold, from 1 to 100 and each once. Only ids: type and price come from the server
/// (INV-02). Whether they weigh at most 6 is a rule of the booking, not syntax (B5).
/// </summary>
public sealed record HoldSeatsRequest([Required, MinLength(1), MaxLength(100)] IReadOnlyList<Guid> SeatIds)
    : IValidatableObject
{
    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SeatIds is not null && SeatIds.Distinct().Count() != SeatIds.Count)
        {
            yield return new ValidationResult("Each seat may be listed once.", [nameof(SeatIds)]);
        }
    }
}

using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Application.Showtimes;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Body of <c>PUT api/manager/showtimes/{showtimeId}</c>: the new time and the whole new price list.</summary>
public sealed record UpdateShowtimeRequest(
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    [Required, MinLength(1)] IReadOnlyList<PriceRequest> Prices);

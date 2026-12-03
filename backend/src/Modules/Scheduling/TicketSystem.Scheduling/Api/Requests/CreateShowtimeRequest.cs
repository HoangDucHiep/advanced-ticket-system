using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Application.Showtimes;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Body of <c>POST api/manager/showtimes</c>. <c>EndsAt</c> may be left out: the movie's running time is used.</summary>
public sealed record CreateShowtimeRequest(
    Guid MovieId,
    Guid RoomId,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    [Required, MinLength(1)] IReadOnlyList<PriceRequest> Prices);

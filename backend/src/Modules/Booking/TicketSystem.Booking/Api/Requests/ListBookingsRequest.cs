using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Booking.Api.Requests;

/// <summary>Query string of the list of bookings: page from 1, at most 100 items per page. Syntax is checked here (B5).</summary>
public sealed record ListBookingsRequest(
    [Range(1, 10_000)] int Page = 1,
    [Range(1, 100)] int PageSize = 20);

using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Query string of <c>GET api/manager/showtimes</c>: optional range of start times, optional status, paging.</summary>
public sealed record ListManagerShowtimesRequest(
    DateTimeOffset? From,
    DateTimeOffset? To,
    [RegularExpression("^(NotOnSale|OnSale|Cancelled)$")] string? Status,
    [Range(1, 10_000)] int Page = 1,
    [Range(1, 50)] int PageSize = 20);

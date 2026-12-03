using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Query string of a paged list: page from 1, at most 50 items per page. Syntax is checked here (B5).</summary>
public sealed record PageRequest(
    [Range(1, 10_000)] int Page = 1,
    [Range(1, 50)] int PageSize = 20);

using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Body of <c>POST api/admin/movies</c> and <c>PUT api/admin/movies/{movieId}</c>. Syntax is checked here.</summary>
public sealed record SaveMovieRequest(
    [Required] string Title,
    string? Description,
    [Range(1, int.MaxValue)] int DurationMinutes);

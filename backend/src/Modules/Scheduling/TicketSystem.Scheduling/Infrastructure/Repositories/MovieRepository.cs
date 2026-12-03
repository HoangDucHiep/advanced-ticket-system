using Microsoft.EntityFrameworkCore;

using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Movies;

namespace TicketSystem.Scheduling.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IMovieRepository"/>.</summary>
internal sealed class MovieRepository(SchedulingDbContext db) : IMovieRepository
{
    public Task<Movie?> GetAsync(MovieId id, CancellationToken ct) =>
        db.Movies.SingleOrDefaultAsync(movie => movie.Id == id, ct);

    public void Add(Movie movie) => db.Movies.Add(movie);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

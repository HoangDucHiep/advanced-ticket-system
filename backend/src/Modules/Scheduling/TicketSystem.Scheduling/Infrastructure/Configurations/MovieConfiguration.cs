using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Scheduling.Domain.Movies;

namespace TicketSystem.Scheduling.Infrastructure.Configurations;

/// <summary>Maps <c>scheduling.movies</c> (data-model, "Schema scheduling").</summary>
internal sealed class MovieConfiguration : IEntityTypeConfiguration<Movie>
{
    public void Configure(EntityTypeBuilder<Movie> movie)
    {
        movie.ToTable("movies", table => table.HasCheckConstraint("ck_movies_duration", "duration_minutes > 0"));
        movie.HasKey(m => m.Id);
        movie.Property(m => m.Id).ValueGeneratedNever();

        movie.Property(m => m.Title).IsRequired();
        movie.Property(m => m.DurationMinutes).IsRequired();
        movie.Property(m => m.CreatedAt).IsRequired();
    }
}

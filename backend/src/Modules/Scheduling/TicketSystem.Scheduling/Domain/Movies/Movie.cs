using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Movies;

/// <summary>Aggregate root: a title in the catalog shared by every theater. Only an administrator writes it.</summary>
internal sealed class Movie : AggregateRoot<MovieId>
{
    /// <summary>
	///  For EF materialization only.
	/// </summary>
    private Movie()
    { }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Gets the optional description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the running time, the default length of a showtime.</summary>
    public int DurationMinutes { get; private set; }

    /// <summary>Gets when the movie was added to the catalog.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    private Movie(MovieId id, string title, string? description, int durationMinutes, DateTimeOffset now)
        : base(id)
    {
        Title = title;
        Description = description;
        DurationMinutes = durationMinutes;
        CreatedAt = now;
    }

    /// <summary>Adds a movie to the catalog. The request layer has already checked the syntax</summary>
    public static Movie Create(string title, string? description, int durationMinutes, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

        return new(EntityId.New<MovieId>(), title, description, durationMinutes, now);
    }

    /// <summary>Replaces the editable details.</summary>
    public void Update(string title, string? description, int durationMinutes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);
        Title = title;
        Description = description;
        DurationMinutes = durationMinutes;
    }
}

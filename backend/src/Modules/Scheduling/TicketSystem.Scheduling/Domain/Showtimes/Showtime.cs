using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>
/// Aggregate root: one movie in one room over a time span, with a price per seat type.
/// It can be edited and deleted only while <see cref="ShowtimeStatus.NotOnSale"/>. That a room has
/// no two overlapping showtimes is held by an exclusion constraint in the database, not here.
/// </summary>
internal sealed class Showtime : AggregateRoot<ShowtimeId>
{
    private readonly List<TicketPrice> _prices = [];

    private Showtime(ShowtimeId id, MovieId movieId, RoomId roomId, Guid ownerId, DateTimeOffset now)
        : base(id)
    {
        MovieId = movieId;
        RoomId = roomId;
        OwnerId = ownerId;
        Status = ShowtimeStatus.NotOnSale;
        CreatedAt = now;
    }

    /// <summary>Parameterless constructor for EF materialization only.</summary>
    private Showtime()
    {
    }

    /// <summary>Gets the movie that is shown.</summary>
    public MovieId MovieId { get; private set; }

    /// <summary>Gets the room it is shown in.</summary>
    public RoomId RoomId { get; private set; }

    /// <summary>Gets the owner of the room when the showtime was created; the one who may change it (BR-16).</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>Gets the start.</summary>
    public DateTimeOffset StartsAt { get; private set; }

    /// <summary>Gets the end. The room is free again 15 minutes later (BR-20).</summary>
    public DateTimeOffset EndsAt { get; private set; }

    /// <summary>Gets the state.</summary>
    public ShowtimeStatus Status { get; private set; }

    /// <summary>Gets when the showtime was created.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets when the showtime was cancelled; set by the cancel use case, which is not built yet.</summary>
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Gets the price of each seat type.</summary>
    public IReadOnlyList<TicketPrice> Prices => _prices;

    /// <summary>
    /// Creates a showtime that is not on sale. <paramref name="endsAt"/> defaults to the start plus the running time of
    /// the movie. Raises <see cref="ShowtimeCreatedDomainEvent"/>.
    /// </summary>
    public static Result<Showtime> Create(
        Movie movie,
        Room room,
        DateTimeOffset startsAt,
        DateTimeOffset? endsAt,
        IReadOnlyList<PriceDraft> prices,
        DateTimeOffset now)
    {
        var showtime = new Showtime(EntityId.New<ShowtimeId>(), movie.Id, room.Id, room.OwnerId, now);
        var scheduled = showtime.Schedule(movie, room, startsAt, endsAt, prices, now);
        if (scheduled.IsFailure)
        {
            return scheduled.Error;
        }

        showtime.RaiseDomainEvent(new ShowtimeCreatedDomainEvent(showtime.Id, room.Id, now));
        return showtime;
    }

    /// <summary>Changes the time and the prices. Only while not on sale: tickets may exist afterwards.</summary>
    public Result Reschedule(
        Movie movie,
        Room room,
        DateTimeOffset startsAt,
        DateTimeOffset? endsAt,
        IReadOnlyList<PriceDraft> prices,
        DateTimeOffset now) =>
        Status == ShowtimeStatus.NotOnSale
            ? Schedule(movie, room, startsAt, endsAt, prices, now)
            : ShowtimeErrors.NotEditable;

    /// <summary>Puts the showtime on sale: <c>NotOnSale</c> to <c>OnSale</c>, and only before it starts.</summary>
    public Result OpenSale(DateTimeOffset now)
    {
        if (Status != ShowtimeStatus.NotOnSale)
        {
            return ShowtimeErrors.NotEditable;
        }

        if (StartsAt <= now)
        {
            return ShowtimeErrors.Started;
        }

        Status = ShowtimeStatus.OnSale;
        return Result.Success();
    }

    /// <summary>Marks the showtime for deletion. Only while not on sale. Raises <see cref="ShowtimeDeletedDomainEvent"/>.</summary>
    public Result Delete(DateTimeOffset now)
    {
        if (Status != ShowtimeStatus.NotOnSale)
        {
            return ShowtimeErrors.NotEditable;
        }

        RaiseDomainEvent(new ShowtimeDeletedDomainEvent(Id, now));
        return Result.Success();
    }

    private Result Schedule(
        Movie movie,
        Room room,
        DateTimeOffset startsAt,
        DateTimeOffset? endsAt,
        IReadOnlyList<PriceDraft> prices,
        DateTimeOffset now)
    {
        if (startsAt <= now)
        {
            return ShowtimeErrors.StartsInPast;
        }

        var end = endsAt ?? startsAt.AddMinutes(movie.DurationMinutes);
        if (end <= startsAt)
        {
            return ShowtimeErrors.EndsBeforeStart;
        }

        var priced = PriceEverySeatType(room, prices);
        if (priced.IsFailure)
        {
            return priced.Error;
        }

        StartsAt = startsAt;
        EndsAt = end;
        _prices.Clear();
        _prices.AddRange(priced.Value);
        return Result.Success();
    }

    //  one non-negative price per seat type, and every seat type of the room is priced.
    private static Result<List<TicketPrice>> PriceEverySeatType(Room room, IReadOnlyList<PriceDraft> drafts)
    {
        var priced = new List<TicketPrice>(drafts.Count);
        foreach (var draft in drafts)
        {
            if (!SeatTypeParser.TryParse(draft.SeatType, out var seatType))
            {
                return RoomErrors.InvalidSeatType;
            }

            if (draft.Amount < 0)
            {
                return ShowtimeErrors.NegativePrice;
            }

            priced.Add(new TicketPrice(seatType, draft.Amount));
        }

        if (priced.Select(price => price.SeatType).Distinct().Count() != priced.Count)
        {
            return ShowtimeErrors.DuplicatePrice;
        }

        return room.SeatTypes().All(type => priced.Any(price => price.SeatType == type))
            ? priced
            : ShowtimeErrors.MissingPrice;
    }
}

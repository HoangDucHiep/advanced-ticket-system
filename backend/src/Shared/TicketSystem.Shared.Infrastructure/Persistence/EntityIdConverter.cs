using System;

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>Maps a typed id to the uuid column that stores it.</summary>
internal sealed class EntityIdConverter<TId>() : ValueConverter<TId, Guid>(
    id => id.Value,
    value => Create(value))
    where TId : struct, IEntityId<TId>
{
    // Expression trees cannot call a static abstract member directly (CS8927), so go through a helper.
    private static TId Create(Guid value) => TId.From(value);
}

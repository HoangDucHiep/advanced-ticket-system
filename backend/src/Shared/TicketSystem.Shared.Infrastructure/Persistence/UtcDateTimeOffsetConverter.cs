using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>Npgsql only writes timestamptz with offset 0, so every value is normalized to UTC (C-07).</summary>
internal sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
    value => value.ToUniversalTime(),
    value => value);

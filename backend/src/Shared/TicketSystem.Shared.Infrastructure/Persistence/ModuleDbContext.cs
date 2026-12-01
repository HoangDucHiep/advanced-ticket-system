using Microsoft.EntityFrameworkCore;

using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>
/// Base class of every module DbContext, providing a common configuration for the database context, including a:
/// default schema, snake_case names, enums as text, typed ids as uuid, UTC timestamps.
/// </summary>
public abstract class ModuleDbContext(DbContextOptions options, string schema) : DbContext(options)
{
    protected string Schema { get; } = schema;

    /// <inheritdoc />
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSnakeCaseNamingConvention();
    }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();

        // EF must know a typed id is a scalar before it discovers properties, so the converter is
        // registered per concrete id type here instead of in OnModelCreating.
        foreach (var idType in GetType().Assembly.GetTypes().Where(IsEntityIdStruct))
        {
            var converterType = typeof(EntityIdConverter<>).MakeGenericType(idType);
            configurationBuilder.Properties(idType).HaveConversion(converterType);
        }
    }
    /// <inheritdoc />
    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        ConfigureModule(modelBuilder);
    }

    /// <summary>Module-specific mapping (entity configuration, extensions, outbox).</summary>
    protected virtual void ConfigureModule(ModelBuilder modelBuilder)
    {
    }

    private static bool IsEntityIdStruct(Type type)
    {
        return type is { IsValueType: true, IsAbstract: false } && typeof(IEntityId).IsAssignableFrom(type);
    }
}

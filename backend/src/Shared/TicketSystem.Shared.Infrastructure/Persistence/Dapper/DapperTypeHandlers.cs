using System.Data;
using System.Reflection;

using Dapper;

using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Shared.Infrastructure.Persistence.Dapper;

/// <summary>Registers the Dapper type handlers once for the whole process.</summary>
public static class DapperTypeHandlers
{
    private static readonly Lock Gate = new();
    private static readonly HashSet<Assembly> Registered = [];
    private static bool _common;

    /// <summary>Registers the DateTimeOffset handler and one handler per typed id found in the assemblies.</summary>
    public static void Register(params Assembly[] assemblies)
    {
        lock (Gate)
        {
            if (!_common)
            {
                // DateTimeOffset has a built-in Dapper mapping that wins over handlers unless removed first.
                SqlMapper.RemoveTypeMap(typeof(DateTimeOffset));
                SqlMapper.RemoveTypeMap(typeof(DateTimeOffset?));
                SqlMapper.AddTypeHandler(new DateTimeOffsetHandler());
                _common = true;
            }

            foreach (var assembly in assemblies.Where(Registered.Add))
            {
                foreach (var type in assembly.GetTypes().Where(IsEntityIdStruct))
                {
                    var handler = Activator.CreateInstance(typeof(EntityIdHandler<>).MakeGenericType(type))!;
                    SqlMapper.AddTypeHandler(type, (SqlMapper.ITypeHandler)handler);
                }
            }
        }
    }

    private static bool IsEntityIdStruct(Type type) =>
        type is { IsValueType: true, IsAbstract: false } && typeof(IEntityId).IsAssignableFrom(type);

    private sealed class EntityIdHandler<TId> : SqlMapper.TypeHandler<TId>
        where TId : struct, IEntityId<TId>
    {
        public override void SetValue(IDbDataParameter parameter, TId value)
        {
            parameter.DbType = DbType.Guid;
            parameter.Value = value.Value;
        }

        public override TId Parse(object value) => TId.From((Guid)value);
    }

    private sealed class DateTimeOffsetHandler : SqlMapper.TypeHandler<DateTimeOffset>
    {
        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value) =>
            parameter.Value = value.ToUniversalTime();

        public override DateTimeOffset Parse(object value) => value switch
        {
            DateTimeOffset offset => offset,
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)),
            _ => throw new InvalidCastException($"Cannot read {value.GetType()} as DateTimeOffset."),
        };
    }
}

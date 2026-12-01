using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>
/// The xUnit collection that shares one <see cref="ContainersFixture"/> (Postgres + Redis) between every test class
/// of this assembly that is marked <c>[Collection(ContainersCollection.Name)]</c>.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ContainersCollection : ICollectionFixture<ContainersFixture>
{
    /// <summary>The collection name for <c>[Collection(ContainersCollection.Name)]</c>.</summary>
    public const string Name = ContainersFixture.CollectionName;
}

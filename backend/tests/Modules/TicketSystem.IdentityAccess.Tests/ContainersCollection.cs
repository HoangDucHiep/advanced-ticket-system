using TicketSystem.Testing;

namespace TicketSystem.IdentityAccess.Tests;

/// <summary>
/// The xUnit collection that shares one <see cref="ContainersFixture"/> (Postgres + Redis) between the integration test
/// classes of this assembly. xUnit v2 only finds the definition in the assembly that holds the tests.
/// </summary>
[CollectionDefinition(ContainersFixture.CollectionName)]
public sealed class ContainersCollection : ICollectionFixture<ContainersFixture>;

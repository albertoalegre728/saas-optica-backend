using Xunit;

namespace Optica.IntegrationTests;

[CollectionDefinition("postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresApiFixture>
{
}

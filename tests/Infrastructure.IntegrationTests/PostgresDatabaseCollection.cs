namespace CoMind.Infrastructure.IntegrationTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PostgresDatabaseCollection
    : ICollectionFixture<PostgresDatabaseFixture>
{
    public const string Name = "PostgreSQL integration tests";
}

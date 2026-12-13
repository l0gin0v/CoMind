namespace CoMind.Application.FunctionalTests.Common;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class FunctionalTestCollection
    : ICollectionFixture<PostgresDatabaseFixture>
{
    public const string Name = "Application functional tests";
}

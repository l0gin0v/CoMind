using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class PostgresConnectionTests(
    PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task Database_ShouldConnect_AndHaveAppliedMigrations()
    {
        await using var context =
            new CoMind.Infrastructure.Data.ApplicationDbContext(
                fixture.CreateDbContextOptions());

        var canConnect = await context.Database.CanConnectAsync(TestContext.Current.CancellationToken);
        var appliedMigrations =
            await context.Database.GetAppliedMigrationsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(canConnect);
        Assert.NotEmpty(appliedMigrations);
        Assert.Contains(
            appliedMigrations,
            migration => migration.Contains(
                "AddProcessedSyncOperations",
                StringComparison.Ordinal));
    }
}

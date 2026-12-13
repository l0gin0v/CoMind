using CoMind.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests;

public sealed class PostgresDatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString;

    public PostgresDatabaseFixture()
    {
        _connectionString =
            Environment.GetEnvironmentVariable("COMIND_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "Environment variable COMIND_TEST_CONNECTION is not configured.");
    }

    public DbContextOptions<ApplicationDbContext> CreateDbContextOptions()
    {
        return new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_connectionString)
            .Options;
    }

    public async ValueTask InitializeAsync()
    {
        await using var context = new ApplicationDbContext(CreateDbContextOptions());

        await context.Database.MigrateAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

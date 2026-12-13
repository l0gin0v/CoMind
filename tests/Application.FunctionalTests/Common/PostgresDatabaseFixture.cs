using CoMind.Application.Common.Interfaces;
using CoMind.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CoMind.Application.FunctionalTests.Common;

public sealed class PostgresDatabaseFixture : IAsyncLifetime
{
    private IHost? _host;

    public IServiceProvider Services =>
        _host?.Services
        ?? throw new InvalidOperationException("Test host is not initialized.");

    public async ValueTask InitializeAsync()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("COMIND_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "Environment variable COMIND_TEST_CONNECTION is not configured.");

        var builder = Host.CreateApplicationBuilder();

        builder.Configuration["ConnectionStrings:CoMindDb"] = connectionString;

        builder.Services.AddScoped<TestCurrentUser>();
        builder.Services.AddScoped<IUser>(
            provider => provider.GetRequiredService<TestCurrentUser>());

        builder.Services.AddRouting();
        
        builder.AddApplicationServices();
        builder.AddInfrastructureServices();

        _host = builder.Build();

        await using var scope = _host.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.MigrateAsync();
    }

    public ValueTask DisposeAsync()
    {
        _host?.Dispose();
        return ValueTask.CompletedTask;
    }
}

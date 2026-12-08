using CoMind.Infrastructure.Data;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace CoMind.Application.FunctionalTests.Common;

public abstract class FunctionalTestBase : IAsyncLifetime
{
    private readonly AsyncServiceScope _scope;

    protected FunctionalTestBase(PostgresDatabaseFixture fixture)
    {
        _scope = fixture.Services.CreateAsyncScope();

        var services = _scope.ServiceProvider;

        Mediator = services.GetRequiredService<IMediator>();
        DbContext = services.GetRequiredService<ApplicationDbContext>();
        CurrentUser = services.GetRequiredService<TestCurrentUser>();
    }

    protected IMediator Mediator { get; }

    protected ApplicationDbContext DbContext { get; }

    protected TestCurrentUser CurrentUser { get; }

    protected void SetUser(string userId)
    {
        CurrentUser.Id = userId;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _scope.DisposeAsync();
}

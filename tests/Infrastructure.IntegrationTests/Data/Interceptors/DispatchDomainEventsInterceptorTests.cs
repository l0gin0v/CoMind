using CoMind.Domain.Entities;
using CoMind.Domain.Events;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Interceptors;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoMind.Infrastructure.IntegrationTests.Data.Interceptors;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class DispatchDomainEventsInterceptorTests
{
    [Fact]
    public async Task SavingChangesAsync_ShouldPublishDomainEventsAndClearThem()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        var publishedEvents = new List<INotification>();
        using var serviceProvider = CreateServiceProvider(publishedEvents);

        var mediator = serviceProvider.GetRequiredService<IMediator>();
        var options = CreateOptions(mediator);

        await using var context = new ApplicationDbContext(options);

        var note = Note.Create(userId, "Event test", "Content", noteId);
        context.Notes.Add(note);

        var domainEvent = Assert.Single(note.DomainEvents);

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var publishedEvent = Assert.Single(publishedEvents);

        Assert.Same(domainEvent, publishedEvent);
        Assert.Empty(note.DomainEvents);
    }

    [Fact]
    public async Task SavingChangesAsync_ShouldNotPublishSameEventTwice()
    {
        var userId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        var publishedEvents = new List<INotification>();
        using var serviceProvider = CreateServiceProvider(publishedEvents);

        var mediator = serviceProvider.GetRequiredService<IMediator>();
        var options = CreateOptions(mediator);

        await using var context = new ApplicationDbContext(options);

        var note = Note.Create(userId, "Event test", "Content", noteId);
        context.Notes.Add(note);

        var domainEvent = Assert.Single(note.DomainEvents);

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var publishedEvent = Assert.Single(publishedEvents);

        Assert.Same(domainEvent, publishedEvent);
        Assert.Empty(note.DomainEvents);
    }

    private static ServiceProvider CreateServiceProvider(
        List<INotification> publishedEvents)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssemblyContaining<NoteCreatedEvent>());

        services.AddSingleton<INotificationPublisher>(
            new TestNotificationPublisher(publishedEvents));

        return services.BuildServiceProvider();
    }

    private static DbContextOptions<ApplicationDbContext> CreateOptions(
        IMediator mediator)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("COMIND_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "COMIND_TEST_CONNECTION is not configured.");

        return new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(new DispatchDomainEventsInterceptor(mediator))
            .Options;
    }

    private sealed class TestNotificationPublisher(
        List<INotification> publishedEvents) : INotificationPublisher
    {
        public Task Publish(
            IEnumerable<NotificationHandlerExecutor> handlerExecutors,
            INotification notification,
            CancellationToken cancellationToken)
        {
            publishedEvents.Add(notification);
            return Task.CompletedTask;
        }
    }
}

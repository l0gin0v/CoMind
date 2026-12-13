using CoMind.Application.Common.Interfaces;
using CoMind.Domain.Entities;
using CoMind.Domain.ValueObjects;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data.Interceptors;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class AuditableEntityInterceptorTests(PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task SavingChanges_ShouldSetAuditFields_WhenEntityIsAdded()
    {
        var noteId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";
        var now = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

        var options = CreateOptions(userId, now);

        await using (var context = new ApplicationDbContext(options))
        {
            var note = Note.Create(userId, "Audit test", "Content", noteId);

            context.Notes.Add(note);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var savedNote = await verificationContext.Notes
            .AsNoTracking()
            .SingleAsync(
                x => x.Id == noteId,
                TestContext.Current.CancellationToken);

        Assert.Equal(now, savedNote.CreatedAt);
        Assert.Equal(userId, savedNote.CreatedBy);
        Assert.Equal(now, savedNote.UpdatedAt);
        Assert.Equal(userId, savedNote.UpdatedBy);
    }

    [Fact]
    public async Task SavingChanges_ShouldPreserveCreationFields_WhenEntityIsModified()
    {
        var noteId = Guid.NewGuid();
        var ownerId = $"user-{Guid.NewGuid():N}";
        var editorId = $"user-{Guid.NewGuid():N}";

        var createdAt = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var updatedAt = new DateTimeOffset(2026, 12, 7, 13, 0, 0, TimeSpan.Zero);

        await using (var context = new ApplicationDbContext(
            CreateOptions(ownerId, createdAt)))
        {
            var note = Note.Create(ownerId, "Original title", "Content", noteId);
            context.Notes.Add(note);

            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var context = new ApplicationDbContext(
            CreateOptions(editorId, updatedAt)))
        {
            var note = await context.Notes.SingleAsync(
                x => x.Id == noteId,
                TestContext.Current.CancellationToken);

            context.Entry(note)
                .Property(nameof(Note.Title))
                .CurrentValue = NoteTitle.Create("Updated title");

            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var updatedNote = await verificationContext.Notes
            .AsNoTracking()
            .SingleAsync(
                x => x.Id == noteId,
                TestContext.Current.CancellationToken);

        Assert.Equal(createdAt, updatedNote.CreatedAt);
        Assert.Equal(ownerId, updatedNote.CreatedBy);
        Assert.Equal(updatedAt, updatedNote.UpdatedAt);
        Assert.Equal(editorId, updatedNote.UpdatedBy);
    }

    private DbContextOptions<ApplicationDbContext> CreateOptions(
        string userId,
        DateTimeOffset utcNow)
    {
        return new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(GetConnectionString())
            .AddInterceptors(
                new AuditableEntityInterceptor(
                    new TestUser(userId),
                    new FixedTimeProvider(utcNow)))
            .Options;
    }

    private string GetConnectionString()
    {
        return Environment.GetEnvironmentVariable("COMIND_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "Environment variable COMIND_TEST_CONNECTION is not configured.");
    }

    private sealed class TestUser(string id) : IUser
    {
        public string? Id => id;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

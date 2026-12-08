using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.Features.Sync.Exceptions;
using CoMind.Application.Features.Sync.Models;
using CoMind.Domain.Entities;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class UnitOfWorkTests(PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task ExecuteInTransactionAsync_ShouldCommitChanges_WhenActionSucceeds()
    {
        var noteId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";

        await using (var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions()))
        {
            var unitOfWork = new UnitOfWork(context);
            var note = Note.Create(userId, "Transaction test", "Content", noteId);

            var result = await unitOfWork.ExecuteInTransactionAsync(
                ct =>
                {
                    context.Notes.Add(note);
                    return Task.FromResult(noteId);
                },
                TestContext.Current.CancellationToken);

            Assert.Equal(noteId, result);
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var savedNote = await verificationContext.Notes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                note => note.Id == noteId,
                TestContext.Current.CancellationToken);

        Assert.NotNull(savedNote);
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_ShouldRollbackChanges_WhenActionThrows()
    {
        var noteId = Guid.NewGuid();
        var userId = $"user-{Guid.NewGuid():N}";

        await using (var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions()))
        {
            var unitOfWork = new UnitOfWork(context);
            var note = Note.Create(userId, "Rollback test", "Content", noteId);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => unitOfWork.ExecuteInTransactionAsync<Guid>(
                    ct =>
                    {
                        context.Notes.Add(note);
                        return Task.FromException<Guid>(
                            new InvalidOperationException("Test exception"));
                    },
                    TestContext.Current.CancellationToken));

            Assert.Empty(context.ChangeTracker.Entries());
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var savedNote = await verificationContext.Notes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                note => note.Id == noteId,
                TestContext.Current.CancellationToken);

        Assert.Null(savedNote);
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_ShouldThrowDuplicateProcessedSyncOperationException_WhenOperationIdAlreadyExists()
    {
        var operationId = Guid.NewGuid();

        var record = new ProcessedSyncOperationRecord(
            OperationId: operationId,
            UserId: $"user-{Guid.NewGuid():N}",
            PayloadHash: new string('A', 64),
            Status: SyncResultStatus.Applied,
            ServerVersion: 1,
            ErrorCode: null,
            ErrorMessage: null,
            ProcessedAt: DateTimeOffset.UtcNow);

        // First transaction: save the operation.
        await using (var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions()))
        {
            var unitOfWork = new UnitOfWork(context);
            var repository = new ProcessedSyncOperationRepository(context);

            await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    await repository.AddAsync(record, ct);
                    return true;
                },
                TestContext.Current.CancellationToken);
        }

        // Second transaction: attempt to save the same OperationId.
        await using (var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions()))
        {
            var unitOfWork = new UnitOfWork(context);
            var repository = new ProcessedSyncOperationRepository(context);

            await Assert.ThrowsAsync<DuplicateProcessedSyncOperationException>(
                () => unitOfWork.ExecuteInTransactionAsync(
                    async ct =>
                    {
                        await repository.AddAsync(record, ct);
                        return true;
                    },
                    TestContext.Current.CancellationToken));
        }
    }
}

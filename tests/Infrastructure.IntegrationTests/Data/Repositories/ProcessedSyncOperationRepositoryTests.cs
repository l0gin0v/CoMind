using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.Features.Sync.Models;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data.Repositories;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class ProcessedSyncOperationRepositoryTests(
    PostgresDatabaseFixture fixture)
{
    [Fact]
    public async Task AddAsync_ShouldPersistOperation()
    {
        var record = CreateRecord();

        await using (var context = new ApplicationDbContext(
                         fixture.CreateDbContextOptions()))
        {
            var repository = new ProcessedSyncOperationRepository(context);

            await repository.AddAsync(record, TestContext.Current.CancellationToken);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var verificationContext = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var saved = await verificationContext.ProcessedSyncOperations
            .AsNoTracking()
            .SingleAsync(
                x => x.OperationId == record.OperationId,
                TestContext.Current.CancellationToken);

        Assert.Equal(record.OperationId, saved.OperationId);
        Assert.Equal(record.UserId, saved.UserId);
        Assert.Equal(record.PayloadHash, saved.PayloadHash);
        Assert.Equal(record.Status, saved.Status);
        Assert.Equal(record.ServerVersion, saved.ServerVersion);
        Assert.Equal(record.ErrorCode, saved.ErrorCode);
        Assert.Equal(record.ErrorMessage, saved.ErrorMessage);
        Assert.Equal(
            record.ProcessedAt.ToUniversalTime().Ticks / 10,
            saved.ProcessedAt.ToUniversalTime().Ticks / 10);
    }

    [Fact]
    public async Task GetByOperationIdAsync_ShouldReturnRecord_WhenExists()
    {
        var record = CreateRecord();

        await using (var seedContext = new ApplicationDbContext(
                         fixture.CreateDbContextOptions()))
        {
            seedContext.ProcessedSyncOperations.Add(
                new CoMind.Infrastructure.Data.Entities.ProcessedSyncOperationEntity
                {
                    OperationId = record.OperationId,
                    UserId = record.UserId,
                    PayloadHash = record.PayloadHash,
                    Status = record.Status,
                    ServerVersion = record.ServerVersion,
                    ErrorCode = record.ErrorCode,
                    ErrorMessage = record.ErrorMessage,
                    ProcessedAt = record.ProcessedAt
                });

            await seedContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new ProcessedSyncOperationRepository(context);

        var result = await repository.GetByOperationIdAsync(
            record.OperationId,
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(record.OperationId, result.OperationId);
        Assert.Equal(record.UserId, result.UserId);
        Assert.Equal(record.PayloadHash, result.PayloadHash);
        Assert.Equal(record.Status, result.Status);
        Assert.Equal(record.ServerVersion, result.ServerVersion);
        Assert.Equal(record.ErrorCode, result.ErrorCode);
        Assert.Equal(record.ErrorMessage, result.ErrorMessage);
        Assert.Equal(
            record.ProcessedAt.ToUniversalTime().Ticks / 10,
            result.ProcessedAt.ToUniversalTime().Ticks / 10);
    }

    [Fact]
    public async Task GetByOperationIdAsync_ShouldReturnNull_WhenNotFound()
    {
        await using var context = new ApplicationDbContext(
            fixture.CreateDbContextOptions());

        var repository = new ProcessedSyncOperationRepository(context);

        var result = await repository.GetByOperationIdAsync(
            Guid.NewGuid(),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    private static ProcessedSyncOperationRecord CreateRecord()
    {
        return new ProcessedSyncOperationRecord(
            OperationId: Guid.NewGuid(),
            UserId: $"user-{Guid.NewGuid():N}",
            PayloadHash: new string('A', 64),
            Status: SyncResultStatus.Applied,
            ServerVersion: 1,
            ErrorCode: null,
            ErrorMessage: null,
            ProcessedAt: DateTimeOffset.UtcNow);
    }
}

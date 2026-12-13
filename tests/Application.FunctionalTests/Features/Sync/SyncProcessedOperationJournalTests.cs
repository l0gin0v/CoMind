using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class SyncProcessedOperationJournalTests(
    PostgresDatabaseFixture fixture) : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldPersistAppliedResultInJournal()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operation = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "Journal tag");

        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(1, result.ServerVersion);

        var record = await DbContext.ProcessedSyncOperations
            .AsNoTracking()
            .SingleAsync(x => x.OperationId == operation.OperationId, ct);

        Assert.Equal(operation.OperationId, record.OperationId);
        Assert.Equal(SyncResultStatus.Applied, record.Status);
        Assert.Equal(1, record.ServerVersion);
        Assert.Null(record.ErrorCode);
    }

    [Fact]
    public async Task ProcessSync_ShouldPersistConflictResultInJournal()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = Guid.NewGuid();

        var createOperation = CreateTagOperation(
            Guid.NewGuid(), tagId, "Original tag");

        var createResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([createOperation])), ct);

        Assert.Equal(
            SyncResultStatus.Applied,
            Assert.Single(createResponse.Results).Status);

        var conflictingOperation = UpdateTagOperation(
            Guid.NewGuid(), tagId, 0, "Changed tag");

        var response = await Mediator.Send(
            new ProcessSyncCommand(
                new SyncRequestDto([conflictingOperation])), ct);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Conflict, result.Status);
        Assert.Equal(1, result.ServerVersion);
        Assert.Equal("VersionConflict", result.ErrorCode);

        var record = await DbContext.ProcessedSyncOperations
            .AsNoTracking()
            .SingleAsync(
                x => x.OperationId == conflictingOperation.OperationId, ct);

        Assert.Equal(SyncResultStatus.Conflict, record.Status);
        Assert.Equal(1, record.ServerVersion);
        Assert.Equal("VersionConflict", record.ErrorCode);
    }

    [Fact]
    public async Task ProcessSync_ShouldPersistRejectedResultInJournal()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        // Create с BaseVersion != 0 должен быть отклонён.
        var operation = CreateTagOperation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Rejected tag",
            baseVersion: 1);

        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("InvalidCreate", result.ErrorCode);

        var record = await DbContext.ProcessedSyncOperations
            .AsNoTracking()
            .SingleAsync(x => x.OperationId == operation.OperationId, ct);

        Assert.Equal(SyncResultStatus.Rejected, record.Status);
        Assert.Equal("InvalidCreate", record.ErrorCode);
        Assert.Null(record.ServerVersion);
    }

    [Fact]
    public async Task ProcessSync_ShouldNotCreateDuplicateJournalRecord_WhenOperationIsRetried()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operation = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "Retry tag");

        var command = new ProcessSyncCommand(
            new SyncRequestDto([operation]));

        var firstResponse = await Mediator.Send(command, ct);
        var retryResponse = await Mediator.Send(command, ct);

        var firstResult = Assert.Single(firstResponse.Results);
        var retryResult = Assert.Single(retryResponse.Results);

        Assert.Equal(SyncResultStatus.Applied, firstResult.Status);
        Assert.Equal(SyncResultStatus.Applied, retryResult.Status);
        Assert.Equal(firstResult.ServerVersion, retryResult.ServerVersion);

        var journalCount = await DbContext.ProcessedSyncOperations
            .AsNoTracking()
            .CountAsync(x => x.OperationId == operation.OperationId, ct);

        Assert.Equal(1, journalCount);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == operation.EntityId, ct);

        Assert.Equal(1, tag.SyncVersion.Value);
    }

    private static SyncOperationDto CreateTagOperation(
        Guid operationId,
        Guid tagId,
        string name,
        long baseVersion = 0)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            tagId,
            SyncEntityType.Tag,
            OperationType.Create,
            baseVersion,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    name,
                    "#4CAF50",
                    false,
                    now,
                    "test-client",
                    now,
                    "test-client",
                    null,
                    null),
                null));
    }

    private static SyncOperationDto UpdateTagOperation(
        Guid operationId,
        Guid tagId,
        long baseVersion,
        string name)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            tagId,
            SyncEntityType.Tag,
            OperationType.Update,
            baseVersion,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    name,
                    "#4CAF50",
                    false,
                    now,
                    "test-client",
                    now,
                    "test-client",
                    null,
                    null),
                null));
    }
}

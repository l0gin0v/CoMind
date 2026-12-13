using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class SyncIdempotencyTests(
    PostgresDatabaseFixture fixture) : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldReturnOriginalResult_WhenSameOperationIsRetried()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operation = CreateTagOperation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Original tag");

        var firstResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var retryResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var firstResult = Assert.Single(firstResponse.Results);
        var retryResult = Assert.Single(retryResponse.Results);

        Assert.Equal(SyncResultStatus.Applied, firstResult.Status);
        Assert.Equal(SyncResultStatus.Applied, retryResult.Status);
        Assert.Equal(firstResult.OperationId, retryResult.OperationId);
        Assert.Equal(firstResult.ServerVersion, retryResult.ServerVersion);
        Assert.Equal(1, retryResult.ServerVersion);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == operation.EntityId, ct);

        Assert.Equal("original tag", tag.Name.Value);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectOperationIdReuse_WhenPayloadDiffers()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operationId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var originalOperation = CreateTagOperation(
            operationId,
            entityId,
            "Original tag");

        var changedOperation = CreateTagOperation(
            operationId,
            entityId,
            "Changed tag");

        var firstResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([originalOperation])), ct);

        var retryResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([changedOperation])), ct);

        var firstResult = Assert.Single(firstResponse.Results);
        var retryResult = Assert.Single(retryResponse.Results);

        Assert.Equal(SyncResultStatus.Applied, firstResult.Status);
        Assert.Equal(SyncResultStatus.Rejected, retryResult.Status);
        Assert.Equal("OperationIdReuse", retryResult.ErrorCode);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == entityId, ct);

        Assert.Equal("original tag", tag.Name.Value);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectOperationIdReuse_WhenUserDiffers()
    {
        var ct = TestContext.Current.CancellationToken;

        var operation = CreateTagOperation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Original tag");

        SetUser($"user-{Guid.NewGuid():N}");

        var firstResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var firstResult = Assert.Single(firstResponse.Results);

        Assert.Equal(SyncResultStatus.Applied, firstResult.Status);

        SetUser($"user-{Guid.NewGuid():N}");

        var retryResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        var retryResult = Assert.Single(retryResponse.Results);

        Assert.Equal(SyncResultStatus.Rejected, retryResult.Status);
        Assert.Equal("OperationIdReuse", retryResult.ErrorCode);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == operation.EntityId, ct);

        Assert.Equal("original tag", tag.Name.Value);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    private static SyncOperationDto CreateTagOperation(
        Guid operationId,
        Guid entityId,
        string name)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            entityId,
            SyncEntityType.Tag,
            OperationType.Create,
            0,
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

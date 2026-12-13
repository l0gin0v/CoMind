using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class SyncBatchTests(
    PostgresDatabaseFixture fixture) : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldProcessAllOperationsInBatch()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagOperation = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "First tag");

        var secondTagOperation = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "Second tag");

        var response = await Mediator.Send(
            new ProcessSyncCommand(
                new SyncRequestDto([tagOperation, secondTagOperation])), ct);

        Assert.Equal(2, response.Results.Count);
        Assert.All(response.Results, result =>
            Assert.Equal(SyncResultStatus.Applied, result.Status));

        Assert.Equal(
            2,
            await DbContext.Tags.CountAsync(
                x => x.Id == tagOperation.EntityId ||
                     x.Id == secondTagOperation.EntityId, ct));
    }

    [Fact]
    public async Task ProcessSync_ShouldContinueBatch_WhenOneOperationConflicts()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = Guid.NewGuid();

        var createNote = CreateNoteOperation(
            Guid.NewGuid(), noteId, "Original note", "Content");

        var createResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([createNote])), ct);

        Assert.Equal(
            SyncResultStatus.Applied,
            Assert.Single(createResponse.Results).Status);

        // Версия 0 устарела: на сервере уже версия 1.
        var conflictingUpdate = UpdateNoteOperation(
            Guid.NewGuid(), noteId, 0, "Changed note", "Changed content");

        var validTag = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "Valid tag");

        var response = await Mediator.Send(
            new ProcessSyncCommand(
                new SyncRequestDto([conflictingUpdate, validTag])), ct);

        Assert.Equal(2, response.Results.Count);

        var conflictResult = Assert.Single(response.Results, x => x.OperationId == conflictingUpdate.OperationId);

        var appliedResult = Assert.Single(response.Results, x => x.OperationId == validTag.OperationId);

        Assert.Equal(SyncResultStatus.Conflict, conflictResult.Status);
        Assert.Equal(1, conflictResult.ServerVersion);
        Assert.Equal(SyncResultStatus.Applied, appliedResult.Status);
        Assert.Equal(1, appliedResult.ServerVersion);
    }

    [Fact]
    public async Task ProcessSync_ShouldContinueBatch_WhenOneOperationIsRejected()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var invalidComment = CreateCommentOperation(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "test-author");

        var validTag = CreateTagOperation(
            Guid.NewGuid(), Guid.NewGuid(), "Valid tag");

        var response = await Mediator.Send(
            new ProcessSyncCommand(
                new SyncRequestDto([invalidComment, validTag])), ct);

        Assert.Equal(2, response.Results.Count);

        var rejectedResult = Assert.Single(response.Results, x => x.OperationId == invalidComment.OperationId);

        var appliedResult = Assert.Single(response.Results, x => x.OperationId == validTag.OperationId);

        Assert.Equal(SyncResultStatus.Rejected, rejectedResult.Status);
        Assert.Equal(SyncResultStatus.Applied, appliedResult.Status);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectWholeBatch_WhenOperationIdsAreDuplicated()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operationId = Guid.NewGuid();

        var firstOperation = CreateTagOperation(
            operationId, Guid.NewGuid(), "First tag");

        var secondOperation = CreateTagOperation(
            operationId, Guid.NewGuid(), "Second tag");

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await Mediator.Send(
                new ProcessSyncCommand(
                    new SyncRequestDto([firstOperation, secondOperation])), ct));
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectEmptyBatch()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await Mediator.Send(
                new ProcessSyncCommand(new SyncRequestDto([])), ct));
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectBatchExceedingLimit()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var operations = Enumerable.Range(0, 101)
            .Select(_ => CreateTagOperation(
                Guid.NewGuid(), Guid.NewGuid(), "Batch tag"))
            .ToArray();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await Mediator.Send(
                new ProcessSyncCommand(new SyncRequestDto(operations)), ct));
    }

    private static SyncOperationDto CreateTagOperation(
        Guid operationId,
        Guid tagId,
        string name)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            tagId,
            SyncEntityType.Tag,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    name, "#4CAF50", false,
                    now, "test-client", now, "test-client", null, null),
                null));
    }

    private static SyncOperationDto CreateNoteOperation(
        Guid operationId,
        Guid noteId,
        string title,
        string content)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            noteId,
            SyncEntityType.Note,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    title, content, null, false,
                    now, "test-client", now, "test-client", null, null),
                null,
                null));
    }

    private static SyncOperationDto UpdateNoteOperation(
        Guid operationId,
        Guid noteId,
        long baseVersion,
        string title,
        string content)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            noteId,
            SyncEntityType.Note,
            OperationType.Update,
            baseVersion,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    title, content, null, false,
                    now, "test-client", now, "test-client", null, null),
                null,
                null));
    }

    private static SyncOperationDto CreateCommentOperation(
        Guid operationId,
        Guid commentId,
        Guid noteId,
        string authorId)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            commentId,
            SyncEntityType.Comment,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Test comment", noteId, authorId, false,
                    now, "test-client", now, "test-client", null, null)));
    }
}

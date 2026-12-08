using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class DeleteRestoreSyncTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldDeleteAndRestoreNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = Guid.NewGuid();

        await SendAndAssertApplied(
            CreateNoteOperation(noteId, false), 1, ct);

        await SendAndAssertApplied(
            CreateNoteOperation(noteId, true, OperationType.Delete, 1), 2, ct);

        var deleted = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.True(deleted.IsDeleted);
        Assert.Equal(2, deleted.SyncVersion.Value);

        await SendAndAssertApplied(
            CreateNoteOperation(noteId, false, OperationType.Update, 2), 3, ct);

        var restored = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.False(restored.IsDeleted);
        Assert.Equal(3, restored.SyncVersion.Value);
    }

    
    [Fact]
    public async Task ProcessSync_ShouldDeleteAndRestoreTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = Guid.NewGuid();

        await SendAndAssertApplied(
            CreateTagOperation(tagId, false), 1, ct);

        await SendAndAssertApplied(
            CreateTagOperation(tagId, true, OperationType.Delete, 1), 2, ct);

        var deleted = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.True(deleted.IsDeleted);
        Assert.Equal(2, deleted.SyncVersion.Value);

        var restoreOperation = CreateTagOperation(
            tagId, false, OperationType.Update, 2);

        var restoreResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(
                new SyncRequestDto([restoreOperation])), ct)).Results);

        Assert.True(
            restoreResult.Status == SyncResultStatus.Applied,
            $"Status: {restoreResult.Status}; " +
            $"ErrorCode: {restoreResult.ErrorCode}; " +
            $"ErrorMessage: {restoreResult.ErrorMessage}; " +
            $"ServerVersion: {restoreResult.ServerVersion}");

        Assert.Equal(3, restoreResult.ServerVersion);

        var restored = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.False(restored.IsDeleted);
        Assert.Equal(3, restored.SyncVersion.Value);
    }


    [Fact]
    public async Task ProcessSync_ShouldDeleteAndRestoreComment()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        await SendAndAssertApplied(
            CreateNoteOperation(noteId, false), 1, ct);

        await SendAndAssertApplied(
            CreateCommentOperation(commentId, noteId, userId, false),
            1, ct);

        await SendAndAssertApplied(
            CreateCommentOperation(
                commentId, noteId, userId, true,
                OperationType.Delete, 1), 2, ct);

        var deleted = await DbContext.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, ct);

        Assert.True(deleted.IsDeleted);
        Assert.Equal(2, deleted.SyncVersion.Value);

        await SendAndAssertApplied(
            CreateCommentOperation(
                commentId, noteId, userId, false,
                OperationType.Update, 2), 3, ct);

        var restored = await DbContext.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, ct);

        Assert.False(restored.IsDeleted);
        Assert.Equal(3, restored.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectDeletingTagAssignedToNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = Guid.NewGuid();
        var noteId = Guid.NewGuid();

        await SendAndAssertApplied(
            CreateTagOperation(tagId, false), 1, ct);

        await SendAndAssertApplied(
            CreateNoteOperation(noteId, false, tagId: tagId), 1, ct);

        var delete = CreateTagOperation(
            tagId, true, OperationType.Delete, 1);

        var result = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([delete])), ct)).Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("TagInUse", result.ErrorCode);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.False(tag.IsDeleted);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    private async Task SendAndAssertApplied(
        SyncOperationDto operation,
        long expectedVersion,
        CancellationToken ct)
    {
        var result = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(expectedVersion, result.ServerVersion);
    }

    private static SyncOperationDto CreateNoteOperation(
        Guid noteId,
        bool isDeleted,
        OperationType operationType = OperationType.Create,
        long baseVersion = 0,
        Guid? tagId = null)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            noteId,
            SyncEntityType.Note,
            operationType,
            baseVersion,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    "Test note", "Content", tagId, isDeleted,
                    now, null, now, null, null, null),
                null,
                null));
    }

    private static SyncOperationDto CreateTagOperation(
        Guid tagId,
        bool isDeleted,
        OperationType operationType = OperationType.Create,
        long baseVersion = 0)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            tagId,
            SyncEntityType.Tag,
            operationType,
            baseVersion,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "Test tag", "#4CAF50", isDeleted,
                    now, null, now, null, null, null),
                null));
    }

    private static SyncOperationDto CreateCommentOperation(
        Guid commentId,
        Guid noteId,
        string authorId,
        bool isDeleted,
        OperationType operationType = OperationType.Create,
        long baseVersion = 0)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            commentId,
            SyncEntityType.Comment,
            operationType,
            baseVersion,
            new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Test comment", noteId, authorId, isDeleted,
                    now, null, now, null, null, null)));
    }
}

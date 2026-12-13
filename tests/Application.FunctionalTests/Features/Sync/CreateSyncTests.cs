using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class CreateSyncTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldCreateTagNoteAndComment()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var tagId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto(
            [
                CreateTagOperation(tagId),
                CreateNoteOperation(noteId, tagId),
                CreateCommentOperation(commentId, noteId, userId)
            ])),
            ct);

        Assert.Equal(3, response.Results.Count);
        Assert.All(response.Results, result =>
        {
            Assert.Equal(SyncResultStatus.Applied, result.Status);
            Assert.Equal(1, result.ServerVersion);
            Assert.Null(result.ErrorCode);
        });

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        var comment = await DbContext.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, ct);

        Assert.Equal(userId, tag.UserId);
        Assert.Equal(userId, note.UserId);
        Assert.Equal(tagId, note.TagId);
        Assert.Equal(noteId, comment.NoteId);
        Assert.Equal(userId, comment.AuthorId);

        Assert.Equal(1, tag.SyncVersion.Value);
        Assert.Equal(1, note.SyncVersion.Value);
        Assert.Equal(1, comment.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectInvalidCreateAndContinueBatch()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var invalidNoteId = Guid.NewGuid();
        var validTagId = Guid.NewGuid();

        var invalidNoteOperation = CreateNoteOperation(
            invalidNoteId,
            title: " ");

        var validTagOperation = CreateTagOperation(validTagId);

        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto(
            [
                invalidNoteOperation,
                validTagOperation
            ])),
            ct);

        Assert.Equal(2, response.Results.Count);

        var rejected = response.Results[0];
        Assert.Equal(SyncResultStatus.Rejected, rejected.Status);
        Assert.Equal(invalidNoteOperation.OperationId, rejected.OperationId);

        var applied = response.Results[1];
        Assert.Equal(SyncResultStatus.Applied, applied.Status);
        Assert.Equal(validTagOperation.OperationId, applied.OperationId);
        Assert.Equal(1, applied.ServerVersion);

        Assert.False(await DbContext.Notes
            .AnyAsync(x => x.Id == invalidNoteId, ct));

        Assert.True(await DbContext.Tags
            .AnyAsync(x => x.Id == validTagId, ct));
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectCommentForMissingNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var commentId = Guid.NewGuid();
        var missingNoteId = Guid.NewGuid();

        var operation = CreateCommentOperation(
            commentId,
            missingNoteId,
            userId);

        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])),
            ct);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal(operation.OperationId, result.OperationId);
        Assert.Equal("ParentNoteNotFound", result.ErrorCode);

        Assert.False(await DbContext.Comments
            .AnyAsync(x => x.Id == commentId, ct));
    }

    private static SyncOperationDto CreateNoteOperation(
        Guid noteId,
        Guid? tagId = null,
        string title = "Test note")
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            noteId,
            SyncEntityType.Note,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    title,
                    "Test content",
                    tagId,
                    false,
                    now,
                    null,
                    now,
                    null,
                    null,
                    null),
                null,
                null));
    }

    private static SyncOperationDto CreateTagOperation(Guid tagId)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            tagId,
            SyncEntityType.Tag,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "Test tag",
                    "#4CAF50",
                    false,
                    now,
                    null,
                    now,
                    null,
                    null,
                    null),
                null));
    }

    private static SyncOperationDto CreateCommentOperation(
        Guid commentId,
        Guid noteId,
        string authorId)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            Guid.NewGuid(),
            commentId,
            SyncEntityType.Comment,
            OperationType.Create,
            0,
            new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Test comment",
                    noteId,
                    authorId,
                    false,
                    now,
                    null,
                    now,
                    null,
                    null,
                    null)));
    }
}

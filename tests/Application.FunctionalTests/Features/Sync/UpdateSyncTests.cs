using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class UpdateSyncTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldUpdateNoteAndIncrementVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = Guid.NewGuid();

        var create = CreateNoteOperation(noteId, "Original", "Content");
        var createResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([create])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, createResult.Status);
        Assert.Equal(1, createResult.ServerVersion);

        var update = CreateNoteOperation(
            noteId, "Updated", "New content",
            OperationType.Update, baseVersion: 1);

        var updateResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([update])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, updateResult.Status);
        Assert.Equal(2, updateResult.ServerVersion);

        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.Equal("Updated", note.Title.Value);
        Assert.Equal("New content", note.Content.Markdown);
        Assert.Equal(2, note.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldUpdateTagAndIncrementVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = Guid.NewGuid();

        var create = CreateTagOperation(tagId, "Original");
        var createResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([create])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, createResult.Status);
        Assert.Equal(1, createResult.ServerVersion);

        var update = CreateTagOperation(
            tagId, "Updated", OperationType.Update, 1, "#4CAF50");

        var updateResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([update])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, updateResult.Status);
        Assert.Equal(2, updateResult.ServerVersion);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.Equal("updated", tag.Name.Value);
        Assert.Equal("#4CAF50", tag.Color?.Code);
        Assert.Equal(2, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldUpdateCommentAndIncrementVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var createNote = CreateNoteOperation(noteId, "Note", "Content");
        var createComment = CreateCommentOperation(
            commentId, noteId, userId, "Original");

        var createResponse = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto(
                [createNote, createComment])), ct);

        Assert.All(createResponse.Results, result =>
        {
            Assert.Equal(SyncResultStatus.Applied, result.Status);
            Assert.Equal(1, result.ServerVersion);
        });

        var update = CreateCommentOperation(
            commentId, noteId, userId, "Updated",
            OperationType.Update, 1);

        var updateResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([update])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, updateResult.Status);
        Assert.Equal(2, updateResult.ServerVersion);

        var comment = await DbContext.Comments
            .AsNoTracking()
            .SingleAsync(x => x.Id == commentId, ct);

        Assert.Equal("Updated", comment.Content);
        Assert.Equal(2, comment.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldReturnConflictForOutdatedVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = Guid.NewGuid();

        var create = CreateNoteOperation(noteId, "Original", "Content");
        await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([create])), ct);

        var firstUpdate = CreateNoteOperation(
            noteId, "First update", "Content",
            OperationType.Update, 1);

        var firstResult = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([firstUpdate])), ct)).Results);

        Assert.Equal(SyncResultStatus.Applied, firstResult.Status);
        Assert.Equal(2, firstResult.ServerVersion);

        var staleUpdate = CreateNoteOperation(
            noteId, "Stale update", "Content",
            OperationType.Update, 1);

        var conflict = Assert.Single((await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([staleUpdate])), ct)).Results);

        Assert.Equal(SyncResultStatus.Conflict, conflict.Status);
        Assert.Equal(2, conflict.ServerVersion);
        Assert.Equal("VersionConflict", conflict.ErrorCode);

        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.Equal("First update", note.Title.Value);
        Assert.Equal(2, note.SyncVersion.Value);
    }

    private static SyncOperationDto CreateNoteOperation(
        Guid noteId,
        string title,
        string content,
        OperationType operationType = OperationType.Create,
        long baseVersion = 0)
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
                    title, content, null, false,
                    now, null, now, null, null, null),
                null,
                null));
    }

    private static SyncOperationDto CreateTagOperation(
        Guid tagId,
        string name,
        OperationType operationType = OperationType.Create,
        long baseVersion = 0,
        string? color = null)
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
                    name, color, false,
                    now, null, now, null, null, null),
                null));
    }

    private static SyncOperationDto CreateCommentOperation(
        Guid commentId,
        Guid noteId,
        string authorId,
        string content,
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
                    content, noteId, authorId, false,
                    now, null, now, null, null, null)));
    }
}

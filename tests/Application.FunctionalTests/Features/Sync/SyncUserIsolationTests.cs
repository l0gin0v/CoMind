using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.FunctionalTests.Common;
using CoMind.Domain.Enums;
using CoMind.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Sync;

[Collection(FunctionalTestCollection.Name)]
public sealed class SyncUserIsolationTests(
    PostgresDatabaseFixture fixture) : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task ProcessSync_ShouldRejectUpdatingAnotherUsersNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var attackerId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        SetUser(ownerId);
        await SendAndAssertApplied(
            CreateNoteOperation(Guid.NewGuid(), noteId, "Original", "Content"),
            ct);

        SetUser(attackerId);
        var operation = UpdateNoteOperation(
            Guid.NewGuid(), noteId, 1, "Changed", "Changed content");

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.Equal(ownerId, note.UserId);
        Assert.Equal("Original", note.Title.Value);
        Assert.Equal("Content", note.Content.Markdown);
        Assert.Equal(1, note.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectDeletingAnotherUsersNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var attackerId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        SetUser(ownerId);
        await SendAndAssertApplied(
            CreateNoteOperation(Guid.NewGuid(), noteId, "Original", "Content"),
            ct);

        SetUser(attackerId);
        var operation = DeleteNoteOperation(
            Guid.NewGuid(), noteId, 1, "Original", "Content");

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleAsync(x => x.Id == noteId, ct);

        Assert.False(note.IsDeleted);
        Assert.Equal(1, note.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectUpdatingAnotherUsersTag()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var attackerId = $"user-{Guid.NewGuid():N}";
        var tagId = Guid.NewGuid();

        SetUser(ownerId);
        await SendAndAssertApplied(
            CreateTagOperation(Guid.NewGuid(), tagId, "Original"),
            ct);

        SetUser(attackerId);
        var operation = UpdateTagOperation(
            Guid.NewGuid(), tagId, 1, "Changed", "#5C6BC0");

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.Equal(ownerId, tag.UserId);
        Assert.Equal("original", tag.Name.Value);
        Assert.Equal(Color.From("#4CAF50"), tag.Color);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectDeletingAnotherUsersTag()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        var attackerId = $"user-{Guid.NewGuid():N}";
        var tagId = Guid.NewGuid();

        SetUser(ownerId);
        await SendAndAssertApplied(
            CreateTagOperation(Guid.NewGuid(), tagId, "Original"),
            ct);

        SetUser(attackerId);
        var operation = DeleteTagOperation(
            Guid.NewGuid(), tagId, 1, "Original");

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.False(tag.IsDeleted);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectAssigningAnotherUsersTagToNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var tagOwnerId = $"user-{Guid.NewGuid():N}";
        var noteOwnerId = $"user-{Guid.NewGuid():N}";
        var tagId = Guid.NewGuid();
        var noteId = Guid.NewGuid();

        SetUser(tagOwnerId);
        await SendAndAssertApplied(
            CreateTagOperation(Guid.NewGuid(), tagId, "Foreign tag"),
            ct);

        SetUser(noteOwnerId);
        var operation = CreateNoteOperation(
            Guid.NewGuid(), noteId, "My note", "Content", tagId);

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var noteExists = await DbContext.Notes
            .AsNoTracking()
            .AnyAsync(x => x.Id == noteId, ct);

        Assert.False(noteExists);

        var tag = await DbContext.Tags
            .AsNoTracking()
            .SingleAsync(x => x.Id == tagId, ct);

        Assert.Equal(tagOwnerId, tag.UserId);
        Assert.Equal(1, tag.SyncVersion.Value);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectCommentWithAnotherAuthorId()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteOwnerId = $"user-{Guid.NewGuid():N}";
        var forgedAuthorId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        SetUser(noteOwnerId);
        await SendAndAssertApplied(
            CreateNoteOperation(Guid.NewGuid(), noteId, "My note", "Content"),
            ct);

        var commentId = Guid.NewGuid();
        var operation = CreateCommentOperation(
            Guid.NewGuid(),
            commentId,
            noteId,
            forgedAuthorId);

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var commentExists = await DbContext.Comments
            .AsNoTracking()
            .AnyAsync(x => x.Id == commentId, ct);

        Assert.False(commentExists);
    }

    [Fact]
    public async Task ProcessSync_ShouldRejectCommentForAnotherUsersNote()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteOwnerId = $"user-{Guid.NewGuid():N}";
        var attackerId = $"user-{Guid.NewGuid():N}";
        var noteId = Guid.NewGuid();

        SetUser(noteOwnerId);
        await SendAndAssertApplied(
            CreateNoteOperation(Guid.NewGuid(), noteId, "My note", "Content"),
            ct);

        SetUser(attackerId);
        var commentId = Guid.NewGuid();
        var operation = CreateCommentOperation(
            Guid.NewGuid(),
            commentId,
            noteId,
            attackerId);

        var result = await SendAndGetSingleResult(operation, ct);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        var commentExists = await DbContext.Comments
            .AsNoTracking()
            .AnyAsync(x => x.Id == commentId, ct);

        Assert.False(commentExists);
    }

    private async Task SendAndAssertApplied(
        SyncOperationDto operation,
        CancellationToken ct)
    {
        var result = await SendAndGetSingleResult(operation, ct);
        Assert.Equal(SyncResultStatus.Applied, result.Status);
    }

    private async Task<SyncResultDto> SendAndGetSingleResult(
        SyncOperationDto operation,
        CancellationToken ct)
    {
        var response = await Mediator.Send(
            new ProcessSyncCommand(new SyncRequestDto([operation])), ct);

        return Assert.Single(response.Results);
    }

    private static SyncOperationDto CreateNoteOperation(
        Guid operationId,
        Guid noteId,
        string title,
        string content,
        Guid? tagId = null)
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
                    title, content, tagId, false,
                    now, "test-client", now, "test-client", null, null),
                null,
                null));
    }

    private static SyncOperationDto UpdateNoteOperation(
        Guid operationId,
        Guid noteId,
        long version,
        string title,
        string content)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            noteId,
            SyncEntityType.Note,
            OperationType.Update,
            version,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    title, content, null, false,
                    now, "test-client", now, "test-client", null, null),
                null,
                null));
    }

    private static SyncOperationDto DeleteNoteOperation(
        Guid operationId,
        Guid noteId,
        long version,
        string title,
        string content)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            noteId,
            SyncEntityType.Note,
            OperationType.Delete,
            version,
            new SyncSnapshotDto(
                new NoteSnapshotDto(
                    title, content, null, true,
                    now, "test-client", now, "test-client", now, "test-client"),
                null,
                null));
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

    private static SyncOperationDto UpdateTagOperation(
        Guid operationId,
        Guid tagId,
        long version,
        string name,
        string color)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            tagId,
            SyncEntityType.Tag,
            OperationType.Update,
            version,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    name, color, false,
                    now, "test-client", now, "test-client", null, null),
                null));
    }

    private static SyncOperationDto DeleteTagOperation(
        Guid operationId,
        Guid tagId,
        long version,
        string name)
    {
        var now = DateTimeOffset.UtcNow;

        return new SyncOperationDto(
            operationId,
            tagId,
            SyncEntityType.Tag,
            OperationType.Delete,
            version,
            new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    name, "#4CAF50", true,
                    now, "test-client", now, "test-client", now, "test-client"),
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

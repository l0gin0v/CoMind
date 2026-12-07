
using CoMind.Application.Common.Interfaces;
using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Application.Features.Sync.Interfaces;
using CoMind.Application.Features.Sync.Models;
using CoMind.Domain.Entities;
using CoMind.Domain.Enums;
using CoMind.Domain.ValueObjects;
using Moq;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Sync;

public sealed class ProcessSyncCommandHandlerTests
{
    private readonly Mock<INoteRepository> _notes = new();
    private readonly Mock<ITagRepository> _tags = new();
    private readonly Mock<ICommentRepository> _comments = new();
    private readonly Mock<IProcessedSyncOperationRepository> _processedOperations = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUser> _user = new();

    private ProcessSyncCommandHandler CreateHandler(string? userId = "user-1")
    {
        _user.SetupGet(x => x.Id).Returns(userId);

        return new ProcessSyncCommandHandler(
            _notes.Object,
            _tags.Object,
            _comments.Object,
            _processedOperations.Object,
            _unitOfWork.Object,
            _user.Object);
    }

    [Fact]
    public async Task Handle_ShouldThrowUnauthorized_WhenUserIdIsNull()
    {
        var handler = CreateHandler(null);
        var command = CreateCommand(Array.Empty<SyncOperationDto>());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowUnauthorized_WhenUserIdIsWhitespace()
    {
        var handler = CreateHandler("   ");
        var command = CreateCommand(Array.Empty<SyncOperationDto>());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowArgumentException_WhenBatchIsEmpty()
    {
        var handler = CreateHandler();
        var command = CreateCommand(Array.Empty<SyncOperationDto>());

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowArgumentException_WhenBatchExceedsMaximumSize()
    {
        var handler = CreateHandler();

        var operations = Enumerable
            .Range(0, 101)
            .Select(_ => CreateOperation(Guid.NewGuid()))
            .ToArray();

        var command = CreateCommand(operations);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowArgumentException_WhenBatchContainsNullOperation()
    {
        var handler = CreateHandler();

        var operations = new SyncOperationDto[]
        {
            null!
        };

        var command = CreateCommand(operations);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowArgumentException_WhenBatchContainsDuplicateOperationIds()
    {
        var handler = CreateHandler();
        var operationId = Guid.NewGuid();

        var operations = new[]
        {
            CreateOperation(operationId),
            CreateOperation(operationId)
        };

        var command = CreateCommand(operations);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ShouldThrowOperationCanceledException_WhenCancellationRequested()
    {
        var handler = CreateHandler();
        var command = CreateCommand(
            [CreateOperation(Guid.NewGuid())]);

        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.Handle(command, cancellationTokenSource.Token));
    }
    
    [Fact]
    public async Task Handle_ShouldReturnStoredResult_WhenSameOperationIsSubmittedAgain()
    {
        var handler = CreateHandler();
    
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = Guid.Empty
        };
    
        var command = CreateCommand([operation]);
    
        var firstResponse = await handler.Handle(command, CancellationToken.None);
        var secondResponse = await handler.Handle(command, CancellationToken.None);
    
        var item = Assert.Single(firstResponse.Results);
        var item2 = Assert.Single(secondResponse.Results);

        Assert.Equal(SyncResultStatus.Rejected, item.Status);
        Assert.Equal(firstResponse.Results[0], item2);
    
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperationIdReuse_WhenPayloadIsDifferent()
    {
        var handler = CreateHandler();
    
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = Guid.Empty
        };
    
        var firstCommand = CreateCommand([operation]);
    
        await handler.Handle(firstCommand, CancellationToken.None);
    
        var changedOperation = operation with
        {
            Snapshot = operation.Snapshot with
            {
                Note = operation.Snapshot.Note! with
                {
                    Content = "Changed content"
                }
            }
        };
    
        var secondCommand = CreateCommand([changedOperation]);
    
        var response = await handler.Handle(secondCommand, CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
        Assert.Equal("OperationIdReuse", response.Results[0].ErrorCode);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldProcessOtherOperations_WhenOneOperationIsRejected()
    {
        var handler = CreateHandler();
    
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operations = new[]
        {
            CreateOperation(Guid.NewGuid()) with
            {
                EntityId = Guid.Empty
            },
            CreateOperation(Guid.NewGuid()) with
            {
                EntityId = Guid.Empty
            }
        };
    
        var response = await handler.Handle(
            CreateCommand(operations),
            CancellationToken.None);
    
        Assert.Equal(2, response.Results.Count);
        Assert.All(
            response.Results,
            result => Assert.Equal(SyncResultStatus.Rejected, result.Status));
    
        Assert.Equal(2, records.Count);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenOperationIdIsEmpty()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.Empty);
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenEntityIdIsEmpty()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = Guid.Empty
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenBaseVersionIsNegative()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            BaseVersion = -1
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenSnapshotIsNull()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            Snapshot = null!
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, response.Results[0].Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenSnapshotTypeDoesNotMatchEntityType()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var now = DateTimeOffset.UtcNow;
    
        var tagSnapshot = new TagSnapshotDto(
            Name: "work",
            Color: null,
            IsDeleted: false,
            CreatedAt: now,
            CreatedBy: null,
            UpdatedAt: now,
            UpdatedBy: null,
            DeletedAt: null,
            DeletedBy: null);
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityType = SyncEntityType.Note,
            Snapshot = new SyncSnapshotDto(null, tagSnapshot, null)
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenEntityTypeIsUndefined()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityType = (SyncEntityType)999
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectOperation_WhenOperationTypeIsUndefined()
    {
        var handler = CreateHandler();
        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
    
        SetupProcessedOperations(records);
        SetupTransactionExecution();
    
        var operation = CreateOperation(Guid.NewGuid()) with
        {
            OperationType = (OperationType)999
        };
    
        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);
    
        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Rejected, item.Status);
    }
    
    [Fact]
    public async Task Handle_ShouldCreateNote_WhenCreateOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var operationId = Guid.NewGuid();

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Note?)null);

        _notes
            .Setup(x => x.AddAsync(It.IsAny<Note>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var operation = CreateOperation(operationId) with
        {
            EntityId = noteId,
            OperationType = OperationType.Create,
            BaseVersion = 0
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var item = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, item.Status);
        Assert.Equal(1, item.ServerVersion);
        Assert.Null(item.ErrorCode);

        _notes.Verify(
            x => x.AddAsync(It.IsAny<Note>(), It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldUpdateNote_WhenBaseVersionMatches()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Old title", "Old content", noteId);
        note.ApplyServerVersion(SyncVersion.From(1));

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                new NoteSnapshotDto(
                    Title: "New title",
                    Content: "New content",
                    TagId: null,
                    IsDeleted: false,
                    CreatedAt: DateTimeOffset.UtcNow,
                    CreatedBy: "user-1",
                    UpdatedAt: DateTimeOffset.UtcNow,
                    UpdatedBy: "user-1",
                    DeletedAt: null,
                    DeletedBy: null),
                null,
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var item = Assert.Single(response.Results);
        Assert.Equal(SyncResultStatus.Applied, item.Status);
        Assert.Equal(2, response.Results[0].ServerVersion);

        Assert.Equal("New title", note.Title.Value);
        Assert.Equal("New content", note.Content.Markdown);
        Assert.Equal(2, note.SyncVersion.Value);

    }
    
    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenBaseVersionDoesNotMatch()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Current title", "Current content", noteId);

        note.ApplyServerVersion(SyncVersion.From(1));
        note.ApplyServerVersion(SyncVersion.From(2));

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Update,
            BaseVersion = 1
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var item = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Conflict, item.Status);
        Assert.Equal(2, item.ServerVersion);

        Assert.Equal("Current title", note.Title.Value);
        Assert.Equal("Current content", note.Content.Markdown);
        Assert.Equal(2, note.SyncVersion.Value);

        _notes.Verify(
            x => x.Update(It.IsAny<Note>()),
            Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldDeleteNote_WhenDeleteOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Title", "Content", noteId);
        note.ApplyServerVersion(SyncVersion.From(1));

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                new NoteSnapshotDto(
                    "Title", "Content", null, true,
                    now, "user-1", now, "user-1",
                    now, "user-1"),
                null,
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);
        Assert.True(note.IsDeleted);
        Assert.Equal(2, note.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRestoreNote_WhenUpdateContainsActiveSnapshot()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Title", "Content", noteId);

        note.ApplyServerVersion(SyncVersion.From(1));
        note.Delete("user-1");

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                new NoteSnapshotDto(
                    "Title", "Content", null, false,
                    now, "user-1", now, "user-1",
                    null, null),
                null,
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);
        Assert.False(note.IsDeleted);
        Assert.Equal(2, note.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectUpdate_WhenUserIsNotNoteOwner()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Title", "Content", noteId);
        note.ApplyServerVersion(SyncVersion.From(1));

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Update,
            BaseVersion = 1
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.Equal("Title", note.Title.Value);
        Assert.Equal("Content", note.Content.Markdown);
        Assert.Equal(1, note.SyncVersion.Value);

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectDelete_WhenUserIsNotNoteOwner()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Title", "Content", noteId);
        note.ApplyServerVersion(SyncVersion.From(1));

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                new NoteSnapshotDto(
                    "Title", "Content", null, true,
                    now, "user-2", now, "user-2",
                    now, "user-2"),
                null,
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.False(note.IsDeleted);
        Assert.Equal(1, note.SyncVersion.Value);

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectRestore_WhenUserIsNotNoteOwner()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var note = Note.Create("user-1", "Title", "Content", noteId);

        note.ApplyServerVersion(SyncVersion.From(1));
        note.Delete("user-1");

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = noteId,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                new NoteSnapshotDto(
                    "Title", "Content", null, false,
                    now, "user-1", now, "user-1",
                    null, null),
                null,
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.True(note.IsDeleted);
        Assert.Equal(1, note.SyncVersion.Value);

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldCreateTag_WhenCreateOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tag?)null);

        _tags
            .Setup(x => x.AddAsync(It.IsAny<Tag>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Create,
            BaseVersion = 0,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "Work", null, false,
                    now, "client-user", now, "client-user",
                    null, null),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(1, result.ServerVersion);

        _tags.Verify(
            x => x.AddAsync(It.Is<Tag>(tag =>
                    tag.UserId == "user-1" &&
                    tag.Name.Value == "work" &&
                    tag.SyncVersion.Value == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldUpdateTag_WhenBaseVersionMatches()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();
        var tag = Tag.Create("user-1", "work", null, tagId);
        tag.ApplyServerVersion(SyncVersion.From(1));

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "Personal", null, false,
                    now, "user-1", now, "user-1",
                    null, null),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);

        Assert.Equal("personal", tag.Name.Value);
        Assert.Equal(2, tag.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectUpdate_WhenUserIsNotTagOwner()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();
        var tag = Tag.Create("user-1", "work", null, tagId);
        tag.ApplyServerVersion(SyncVersion.From(1));

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "personal", null, false,
                    now, "user-1", now, "user-1",
                    null, null),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.Equal("work", tag.Name.Value);
        Assert.Equal(1, tag.SyncVersion.Value);

        _tags.Verify(x => x.Update(It.IsAny<Tag>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldDeleteTag_WhenDeleteOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();
        var tag = Tag.Create("user-1", "work", null, tagId);
        tag.ApplyServerVersion(SyncVersion.From(1));

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        _tags
            .Setup(x => x.HasNotesAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "work", null, true,
                    now, "user-1", now, "user-1",
                    now, "user-1"),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);

        Assert.True(tag.IsDeleted);
        Assert.Equal(2, tag.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectDelete_WhenTagIsAssignedToNotes()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();
        var tag = Tag.Create("user-1", "work", null, tagId);
        tag.ApplyServerVersion(SyncVersion.From(1));

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        _tags
            .Setup(x => x.HasNotesAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "work", null, true,
                    now, "user-1", now, "user-1",
                    now, "user-1"),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("TagInUse", result.ErrorCode);

        Assert.False(tag.IsDeleted);
        Assert.Equal(1, tag.SyncVersion.Value);

        _tags.Verify(x => x.Update(It.IsAny<Tag>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRestoreTag_WhenUpdateContainsActiveSnapshot()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var tagId = Guid.NewGuid();
        var tag = Tag.Create("user-1", "work", null, tagId);
        tag.ApplyServerVersion(SyncVersion.From(1));
        tag.Delete("user-1");

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = tagId,
            EntityType = SyncEntityType.Tag,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                new TagSnapshotDto(
                    "work", null, false,
                    now, "user-1", now, "user-1",
                    null, null),
                null)
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);

        Assert.False(tag.IsDeleted);
        Assert.Equal(2, tag.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldCreateComment_WhenCreateOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment?)null);

        _comments
            .Setup(x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Create,
            BaseVersion = 0,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "My comment", noteId, "user-1", false,
                    now, "client-user", now, "client-user",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(1, result.ServerVersion);

        _comments.Verify(
            x => x.AddAsync(
                It.Is<Comment>(comment =>
                    comment.AuthorId == "user-1" &&
                    comment.NoteId == noteId &&
                    comment.SyncVersion.Value == 1),
                It.IsAny<CancellationToken>()),
            Times.Once);

        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldUpdateComment_WhenBaseVersionMatches()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "Old comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Updated comment", noteId, "user-1", false,
                    now, "user-1", now, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);
        Assert.Equal(2, comment.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldDeleteComment_WhenDeleteOperationIsValid()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "My comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "My comment", noteId, "user-1", true,
                    now, "user-1", now, "user-1",
                    now, "user-1"))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);

        Assert.True(comment.IsDeleted);
        Assert.Equal(2, comment.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRestoreComment_WhenUpdateContainsActiveSnapshot()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "My comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));
        comment.Delete("user-1", note);

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Restored comment", noteId, "user-1", false,
                    now, "user-1", now, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Applied, result.Status);
        Assert.Equal(2, result.ServerVersion);
        Assert.False(comment.IsDeleted);
        Assert.Equal(2, comment.SyncVersion.Value);
        
        Assert.Single(records);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectUpdate_WhenUserIsNotCommentAuthor()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-2", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "Original comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Modified by another user", noteId, "user-1", false,
                    DateTimeOffset.UtcNow, "user-1",
                    DateTimeOffset.UtcNow, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.Equal("Original comment", comment.Content);
        Assert.Equal(1, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectCreateComment_WhenUserDoesNotOwnNote()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment?)null);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Create,
            BaseVersion = 0,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Comment", noteId, "user-2", false,
                    now, "user-2", now, "user-2",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        _comments.Verify(
            x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectCreateComment_WhenParentNoteIsDeleted()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        note.Delete("user-1");

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment?)null);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Create,
            BaseVersion = 0,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Comment", noteId, "user-1", false,
                    now, "user-1", now, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);

        _comments.Verify(
            x => x.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectDelete_WhenUserIsNotCommentAuthor()
    {
        var handler = CreateHandler("user-2");

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "Original comment", commentId);
        comment.ApplyServerVersion(SyncVersion.From(1));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Original comment", noteId, "user-1", true,
                    now, "user-1", now, "user-1",
                    now, "user-1"))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Forbidden", result.ErrorCode);

        Assert.False(comment.IsDeleted);
        Assert.Equal(1, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectUpdate_WhenParentNoteIsDeleted()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);

        var comment = Comment.Create(note, "user-1", "Original comment", commentId);
        comment.ApplyServerVersion(SyncVersion.From(1));
        
        note.Delete("user-1");

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Updated comment", noteId, "user-1", false,
                    now, "user-1", now, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal("Original comment", comment.Content);
        Assert.Equal(1, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectDelete_WhenParentNoteIsDeleted()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);

        var comment = Comment.Create(note, "user-1", "My comment", commentId);
        comment.ApplyServerVersion(SyncVersion.From(1));
        
        note.Delete("user-1");

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var now = DateTimeOffset.UtcNow;

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Delete,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "My comment", noteId, "user-1", true,
                    now, "user-1", now, "user-1",
                    now, "user-1"))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.False(comment.IsDeleted);
        Assert.Equal(1, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldRejectUpdate_WhenNoteIdIsChanged()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var originalNoteId = Guid.NewGuid();
        var anotherNoteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var originalNote = Note.Create("user-1", "Original", "Content", originalNoteId);
        var comment = Comment.Create(originalNote, "user-1", "My comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Updated comment", anotherNoteId, "user-1", false,
                    DateTimeOffset.UtcNow, "user-1",
                    DateTimeOffset.UtcNow, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Rejected, result.Status);
        Assert.Equal(originalNoteId, comment.NoteId);
        Assert.Equal("My comment", comment.Content);
        Assert.Equal(1, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenCommentBaseVersionDoesNotMatch()
    {
        var handler = CreateHandler();

        var records = new Dictionary<Guid, ProcessedSyncOperationRecord>();
        SetupProcessedOperations(records);
        SetupTransactionExecution();

        var noteId = Guid.NewGuid();
        var commentId = Guid.NewGuid();

        var note = Note.Create("user-1", "Title", "Content", noteId);
        var comment = Comment.Create(note, "user-1", "Server comment", commentId);

        comment.ApplyServerVersion(SyncVersion.From(1));
        comment.ApplyServerVersion(SyncVersion.From(2));

        _comments
            .Setup(x => x.GetByIdAsync(commentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var operation = CreateOperation(Guid.NewGuid()) with
        {
            EntityId = commentId,
            EntityType = SyncEntityType.Comment,
            OperationType = OperationType.Update,
            BaseVersion = 1,
            Snapshot = new SyncSnapshotDto(
                null,
                null,
                new CommentSnapshotDto(
                    "Client comment", noteId, "user-1", false,
                    DateTimeOffset.UtcNow, "user-1",
                    DateTimeOffset.UtcNow, "user-1",
                    null, null))
        };

        var response = await handler.Handle(
            CreateCommand([operation]),
            CancellationToken.None);

        var result = Assert.Single(response.Results);

        Assert.Equal(SyncResultStatus.Conflict, result.Status);
        Assert.Equal(2, result.ServerVersion);

        Assert.Equal("Server comment", comment.Content);
        Assert.Equal(2, comment.SyncVersion.Value);

        _comments.Verify(x => x.Update(It.IsAny<Comment>()), Times.Never);
    }
    
    private void SetupProcessedOperations(
        Dictionary<Guid, ProcessedSyncOperationRecord> records)
    {
        _processedOperations
            .Setup(x => x.GetByOperationIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid operationId, CancellationToken _) =>
                records.GetValueOrDefault(operationId));
    
        _processedOperations
            .Setup(x => x.AddAsync(
                It.IsAny<ProcessedSyncOperationRecord>(),
                It.IsAny<CancellationToken>()))
            .Callback<ProcessedSyncOperationRecord, CancellationToken>(
                (record, _) => records.Add(record.OperationId, record))
            .Returns(Task.CompletedTask);
    }
    
    private void SetupTransactionExecution()
    {
        _unitOfWork
            .Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<SyncResultDto>>>(),
                It.IsAny<CancellationToken>()))
            .Returns((
                Func<CancellationToken, Task<SyncResultDto>> action,
                CancellationToken cancellationToken) => action(cancellationToken));
    }

    private static ProcessSyncCommand CreateCommand(
        IReadOnlyList<SyncOperationDto> operations)
    {
        return new ProcessSyncCommand(new SyncRequestDto(operations));
    }

    private static SyncOperationDto CreateOperation(Guid operationId)
    {
        var now = DateTimeOffset.UtcNow;

        var snapshot = new NoteSnapshotDto(
            Title: "Test note",
            Content: "Test content",
            TagId: null,
            IsDeleted: false,
            CreatedAt: now,
            CreatedBy: null,
            UpdatedAt: now,
            UpdatedBy: null,
            DeletedAt: null,
            DeletedBy: null);

        return new SyncOperationDto(
            OperationId: operationId,
            EntityId: Guid.NewGuid(),
            EntityType: SyncEntityType.Note,
            OperationType: OperationType.Create,
            BaseVersion: 0,
            Snapshot: new SyncSnapshotDto(snapshot, null, null));
    }
}

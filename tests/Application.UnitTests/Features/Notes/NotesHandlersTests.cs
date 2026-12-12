using Ardalis.GuardClauses;
using CoMind.Application.Common.Interfaces;
using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.DeleteNote;
using CoMind.Application.Features.Notes.Commands.RestoreNote;
using CoMind.Application.Features.Notes.Commands.UpdateNote;
using CoMind.Application.Features.Notes.Queries.GetArchivedNotes;
using CoMind.Application.Features.Notes.Queries.GetNotes;
using CoMind.Domain.Entities;
using CoMind.Domain.Exceptions;
using Moq;
using Shouldly;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Notes;

public sealed class NotesHandlersTests
{
    private const string UserId = "user-1";
    private const string OtherUserId = "user-2";

    private readonly Mock<INoteRepository> _notes = new();
    private readonly Mock<ITagRepository> _tags = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUser> _user = new();

    public NotesHandlersTests()
    {
        _user.SetupGet(x => x.Id).Returns(UserId);
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private Note CreateNote(
        string? userId = null,
        string title = "Test note",
        string content = "Test content")
    {
        return Note.Create(userId ?? UserId, title, content);
    }

    private Tag CreateTag(string? userId = null)
    {
        return Tag.Create(userId ?? UserId, "test-tag", null);
    }

    // CreateNote

    [Fact]
    public async Task CreateNote_ShouldCreateAndSaveNote()
    {
        Note? addedNote = null;

        _notes
            .Setup(x => x.AddAsync(
                It.IsAny<Note>(),
                It.IsAny<CancellationToken>()))
            .Callback<Note, CancellationToken>((note, _) => addedNote = note)
            .Returns(Task.CompletedTask);

        var handler = new CreateNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        var result = await handler.Handle(
            new CreateNoteCommand("Title", "Content"),
            CancellationToken.None);

        result.ShouldNotBe(Guid.Empty);
        addedNote.ShouldNotBeNull();
        addedNote.Id.ShouldBe(result);
        addedNote.UserId.ShouldBe(UserId);
        addedNote.Title.Value.ShouldBe("Title");
        addedNote.Content.Markdown.ShouldBe("Content");

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateNote_ShouldThrow_WhenUserIsNotAuthenticated(
        string? userId)
    {
        _user.SetupGet(x => x.Id).Returns(userId);

        var handler = new CreateNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            handler.Handle(
                new CreateNoteCommand("Title", "Content"),
                CancellationToken.None));

        _notes.Verify(
            x => x.AddAsync(It.IsAny<Note>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // UpdateNote

    [Fact]
    public async Task UpdateNote_ShouldUpdateTitleAndContent()
    {
        var note = CreateNote();

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateNoteCommand(note.Id, "New title", "New content", null),
            CancellationToken.None);

        note.Title.Value.ShouldBe("New title");
        note.Content.Markdown.ShouldBe("New content");

        _notes.Verify(x => x.Update(note), Times.Once);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateNote_ShouldAssignTag_WhenTagBelongsToUser()
    {
        var note = CreateNote();
        var tag = CreateTag();

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _tags
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateNoteCommand(note.Id, "Test note", "Test content", tag.Id),
            CancellationToken.None);

        note.TagId.ShouldBe(tag.Id);

        _notes.Verify(x => x.Update(note), Times.Once);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateNote_ShouldRemoveTag_WhenTagIdIsNull()
    {
        var note = CreateNote();
        var tag = CreateTag();

        note.AssignTag(tag);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateNoteCommand(note.Id, "Test note", "Test content", null),
            CancellationToken.None);

        note.TagId.ShouldBeNull();

        _notes.Verify(x => x.Update(note), Times.Once);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateNote_ShouldNotSave_WhenNothingChanged()
    {
        var note = CreateNote();

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateNoteCommand(note.Id, "Test note", "Test content", null),
            CancellationToken.None);

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateNote_ShouldThrow_WhenNoteDoesNotExist()
    {
        var noteId = Guid.NewGuid();

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Note?)null);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateNoteCommand(noteId, "Title", "Content", null),
                CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateNote_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            handler.Handle(
                new UpdateNoteCommand(note.Id, "Title", "Content", null),
                CancellationToken.None));

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateNote_ShouldThrow_WhenTagDoesNotExist()
    {
        var note = CreateNote();
        var tagId = Guid.NewGuid();

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _tags
            .Setup(x => x.GetByIdAsync(tagId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tag?)null);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(
                new UpdateNoteCommand(note.Id, "Test note", "Test content", tagId),
                CancellationToken.None));

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateNote_ShouldThrow_WhenTagBelongsToAnotherUser()
    {
        var note = CreateNote();
        var tag = CreateTag(OtherUserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _tags
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            handler.Handle(
                new UpdateNoteCommand(note.Id, "Test note", "Test content", tag.Id),
                CancellationToken.None));

        note.TagId.ShouldBeNull();
        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateNote_ShouldThrow_WhenTagIsDeleted()
    {
        var note = CreateNote();
        var tag = CreateTag();
        tag.Delete(UserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        _tags
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateNoteCommandHandler(
            _notes.Object,
            _tags.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<InvalidOperationException>(() =>
            handler.Handle(
                new UpdateNoteCommand(note.Id, "Test note", "Test content", tag.Id),
                CancellationToken.None));

        note.TagId.ShouldBeNull();
        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // DeleteNote

    [Fact]
    public async Task DeleteNote_ShouldDeleteAndSave()
    {
        var note = CreateNote();

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new DeleteNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new DeleteNoteCommand(note.Id),
            CancellationToken.None);

        note.IsDeleted.ShouldBeTrue();
        _notes.Verify(x => x.Update(note), Times.Once);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteNote_ShouldThrow_WhenNoteDoesNotExist()
    {
        var noteId = Guid.NewGuid();

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Note?)null);

        var handler = new DeleteNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(new DeleteNoteCommand(noteId), CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteNote_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new DeleteNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(() =>
            handler.Handle(new DeleteNoteCommand(note.Id), CancellationToken.None));

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // RestoreNote

    [Fact]
    public async Task RestoreNote_ShouldRestoreAndSave()
    {
        var note = CreateNote();
        note.Delete(UserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new RestoreNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new RestoreNoteCommand(note.Id),
            CancellationToken.None);

        note.IsDeleted.ShouldBeFalse();
        _notes.Verify(x => x.Update(note), Times.Once);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RestoreNote_ShouldThrow_WhenNoteDoesNotExist()
    {
        var noteId = Guid.NewGuid();

        _notes
            .Setup(x => x.GetByIdAsync(noteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Note?)null);

        var handler = new RestoreNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(() =>
            handler.Handle(new RestoreNoteCommand(noteId), CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RestoreNote_ShouldThrow_WhenNoteBelongsToAnotherUser()
    {
        var note = CreateNote(OtherUserId);
        note.Delete(OtherUserId);

        _notes
            .Setup(x => x.GetByIdAsync(note.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(note);

        var handler = new RestoreNoteCommandHandler(
            _notes.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(() =>
            handler.Handle(new RestoreNoteCommand(note.Id), CancellationToken.None));

        _notes.Verify(x => x.Update(It.IsAny<Note>()), Times.Never);
        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // GetNotes

    [Fact]
    public async Task GetNotes_ShouldReturnOnlyActiveNotes()
    {
        var activeNote = CreateNote(title: "Active");
        var archivedNote = CreateNote(title: "Archived");
        archivedNote.Delete(UserId);

        _notes
            .Setup(x => x.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { activeNote, archivedNote });

        var handler = new GetNotesQueryHandler(_notes.Object, _user.Object);

        var result = await handler.Handle(
            new GetNotesQuery(),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(activeNote.Id);
        result[0].Title.ShouldBe("Active");
        result[0].Content.ShouldBe("Test content");
    }

    [Fact]
    public async Task GetNotes_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns((string?)null);

        var handler = new GetNotesQueryHandler(_notes.Object, _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new GetNotesQuery(), CancellationToken.None));

        _notes.Verify(
            x => x.GetByUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // GetArchivedNotes

    [Fact]
    public async Task GetArchivedNotes_ShouldReturnOnlyDeletedNotes()
    {
        var activeNote = CreateNote(title: "Active");
        var archivedNote = CreateNote(title: "Archived");
        archivedNote.Delete(UserId);

        _notes
            .Setup(x => x.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { activeNote, archivedNote });

        var handler = new GetArchivedNotesQueryHandler(_notes.Object, _user.Object);

        var result = await handler.Handle(
            new GetArchivedNotesQuery(),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(archivedNote.Id);
        result[0].Title.ShouldBe("Archived");
        result[0].Content.ShouldBe("Test content");
    }

    [Fact]
    public async Task GetArchivedNotes_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns(" ");

        var handler = new GetArchivedNotesQueryHandler(_notes.Object, _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            handler.Handle(new GetArchivedNotesQuery(), CancellationToken.None));

        _notes.Verify(
            x => x.GetByUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

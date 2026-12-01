using CoMind.Domain.Entities;
using CoMind.Domain.Events;
using CoMind.Domain.Exceptions;
using CoMind.Domain.ValueObjects;

namespace CoMind.Domain.UnitTests.Entities;

public class CommentTests
{
    private static Note CreateNote()
        => Note.Create("user-1", "Заголовок", "Содержимое");

    private static Comment CreateComment(
        string content = "Привет",
        Note? note = null)
    {
        note ??= CreateNote();
        return Comment.Create(note, "user-1", content);
    }

    // ===== Create =====

    [Fact]
    public void Create_WithValidData_ReturnsComment()
    {
        var note = CreateNote();

        var comment = Comment.Create(note, "user-1", "Привет");

        comment.NoteId.Should().Be(note.Id);
        comment.AuthorId.Should().Be("user-1");
        comment.Content.Should().Be("Привет");
    }

    [Fact]
    public void Create_TrimsContent()
    {
        var comment = CreateComment("   текст   ");

        comment.Content.Should().Be("текст");
    }

    [Fact]
    public void Create_RaisesCommentCreatedEvent()
    {
        var note = CreateNote();

        var comment = Comment.Create(note, "user-1", "текст");

        comment.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<CommentCreatedEvent>()
            .Which.NoteId.Should().Be(note.Id);

        var evt = comment.DomainEvents
            .OfType<CommentCreatedEvent>()
            .Single();

        evt.AuthorId.Should().Be("user-1");
    }

    [Fact]
    public void Create_WithNullNote_Throws()
    {
        var act = () => Comment.Create(null!, "user-1", "текст");

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyAuthor_Throws(string? authorId)
    {
        var note = CreateNote();

        var act = () => Comment.Create(note, authorId!, "текст");

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyContent_Throws(string? content)
    {
        var note = CreateNote();

        var act = () => Comment.Create(note, "user-1", content!);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithContentOver2000Chars_Throws()
    {
        var note = CreateNote();
        var tooLong = new string('a', 2001);

        var act = () => Comment.Create(note, "user-1", tooLong);

        act.Should().Throw<DomainException>()
            .WithMessage("*2000*");
    }

    [Fact]
    public void Create_WithContentExactly2000Chars_Succeeds()
    {
        var note = CreateNote();
        var exact = new string('a', 2000);

        var comment = Comment.Create(note, "user-1", exact);

        comment.Content.Should().HaveLength(2000);
    }

    [Fact]
    public void Create_WithWhitespaceAroundContent_ValidatesTrimmedLength()
    {
        var note = CreateNote();
        var content = $" {new string('a', 2000)} ";

        var comment = Comment.Create(note, "user-1", content);

        comment.Content.Should().HaveLength(2000);
    }

    [Fact]
    public void Create_ForDeletedNote_Throws()
    {
        var note = CreateNote();
        note.Delete("user-1");

        var act = () => Comment.Create(note, "user-1", "текст");

        act.Should().Throw<DomainException>();
    }
    
    
    [Fact]
    public void Create_TrimsAuthorId()
    {
        var comment = Comment.Create(CreateNote(), "  user-1  ", "текст");

        comment.AuthorId.Should().Be("user-1");
    }

    [Fact]
    public void Create_RaisesEventWithTrimmedAuthorId()
    {
        var comment = Comment.Create(CreateNote(), "  user-1  ", "текст");

        var evt = comment.DomainEvents
            .OfType<CommentCreatedEvent>()
            .Single();

        evt.AuthorId.Should().Be("user-1");
    }


    // ===== UpdateContent =====

    [Fact]
    public void UpdateContent_WithNewValue_UpdatesContent()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);

        comment.UpdateContent("новое", "user-1", note);

        comment.Content.Should().Be("новое");
    }

    [Fact]
    public void UpdateContent_TrimsNewValue()
    {
        var note = CreateNote();
        var comment = CreateComment("старое", note);

        comment.UpdateContent("   новое   ", "user-1", note);

        comment.Content.Should().Be("новое");
    }

    [Fact]
    public void UpdateContent_WithSameValue_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment("текст", note);

        var act = () => comment.UpdateContent("текст", "user-1", note);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateContent_FromNotAuthor_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment("текст1", note);

        var act = () => comment.UpdateContent("текст2", "user-2", note);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateContent_WithSameValueAfterTrim_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment("текст", note);

        var act = () => comment.UpdateContent("текст ", "user-1", note);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateContent_WithEmpty_Throws(string? content)
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);

        var act = () => comment.UpdateContent(content!, "user-1", note);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void UpdateContent_WithOver2000Chars_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment("старое", note);

        var act = () => comment.UpdateContent(
            new string('a', 2001),
            "user-1",
            note);

        act.Should().Throw<DomainException>()
            .WithMessage("*2000*");
    }

    [Fact]
    public void UpdateContent_WithWhitespaceAroundContent_ValidatesTrimmedLength()
    {
        var note = CreateNote();
        var comment = CreateComment("старое", note);
        var content = $" {new string('a', 2000)} ";

        var act = () => comment.UpdateContent(content, "user-1", note);

        act.Should().NotThrow();
        comment.Content.Should().HaveLength(2000);
    }

    [Fact]
    public void UpdateContent_ForDeletedNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);

        note.Delete("user-1");

        var act = () => comment.UpdateContent("новое", "user-1", note);

        act.Should().Throw<DomainException>()
            .WithMessage("*удалённой заметки*");
    }

    [Fact]
    public void UpdateContent_WithNullNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);

        var act = () => comment.UpdateContent("новое", "user-1", null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void UpdateContent_WithDifferentNote_Throws()
    {
        var note = CreateNote();
        var anotherNote = CreateNote();
        var comment = CreateComment(note: note);

        var act = () => comment.UpdateContent(
            "новое",
            "user-1",
            anotherNote);

        act.Should().Throw<DomainException>();
    }
    
    
    [Fact]
    public void UpdateContent_TrimsUserId()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);

        comment.UpdateContent("новое", "  user-1  ", note);

        comment.Content.Should().Be("новое");
    }
    
    [Fact]
    public void UpdateContent_DeletedComment_ThrowsDomainException()
    {
        var note = CreateNote();
        var comment = Comment.Create(note, "author-1", "Исходный текст");
        comment.Delete("author-1", note);
        
        var act = () => comment.UpdateContent(
            "Новый текст",
            "author-1",
            note);
        
        act.Should().Throw<DomainException>();
    }
    
    [Fact]
    public void UpdateContent_DeletedComment_KeepsOriginalContent()
    {
        var note = CreateNote();
        var comment = Comment.Create(note, "author-1", "Исходный текст");
        comment.Delete("author-1", note);

        var act = () => comment.UpdateContent("Новый текст", "author-1", note);

        act.Should().Throw<DomainException>();
        comment.Content.Should().Be("Исходный текст");
    }
    
    // ===== Delete =====
    
    [Fact]
    public void Delete_ByAuthor_SoftDeletesComment()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        comment.Delete("user-1", note);
    
        comment.IsDeleted.Should().BeTrue();
        comment.DeletedAt.Should().NotBeNull();
        comment.DeletedBy.Should().Be("user-1");
    }
    
    [Fact]
    public void Delete_TrimsDeletedBy()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        comment.Delete("  user-1  ", note);
    
        comment.DeletedBy.Should().Be("user-1");
    }
    
    [Fact]
    public void Delete_ByAnotherUser_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        var act = () => comment.Delete("user-2", note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeFalse();
        comment.DeletedAt.Should().BeNull();
        comment.DeletedBy.Should().BeNull();
    }
    
    [Fact]
    public void Delete_ByNoteOwnerWhoIsNotAuthor_Throws()
    {
        var note = CreateNote();
        var comment = Comment.Create(note, "user-2", "текст");
    
        var act = () => comment.Delete("user-1", note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeFalse();
    }
    
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Delete_WithEmptyDeletedBy_Throws(string? deletedBy)
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        var act = () => comment.Delete(deletedBy!, note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeFalse();
    }
    
    [Fact]
    public void Delete_WhenAlreadyDeleted_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        var act = () => comment.Delete("user-1", note);
    
        act.Should().Throw<DomainException>();
    }
    
    [Fact]
    public void Delete_WithNullNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        var act = () => comment.Delete("user-1", null!);
    
        act.Should().Throw<ArgumentNullException>();
        comment.IsDeleted.Should().BeFalse();
    }
    
    [Fact]
    public void Delete_WithDifferentNote_Throws()
    {
        var note = CreateNote();
        var anotherNote = CreateNote();
        var comment = CreateComment(note: note);
    
        var act = () => comment.Delete("user-1", anotherNote);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeFalse();
    }
    
    [Fact]
    public void Delete_ForDeletedNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        note.Delete("user-1");
    
        var act = () => comment.Delete("user-1", note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeFalse();
    }
    
    // ===== Restore =====
    
    [Fact]
    public void Restore_ByAuthor_ClearsDeletionData()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        comment.Restore("user-1", note);
    
        comment.IsDeleted.Should().BeFalse();
        comment.DeletedAt.Should().BeNull();
        comment.DeletedBy.Should().BeNull();
    }
    
    [Fact]
    public void Restore_TrimsRestoredBy()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        comment.Restore("  user-1  ", note);
    
        comment.IsDeleted.Should().BeFalse();
    }
    
    [Fact]
    public void Restore_ByAnotherUser_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        var deletedAt = comment.DeletedAt;
        var deletedBy = comment.DeletedBy;
    
        var act = () => comment.Restore("user-2", note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeTrue();
        comment.DeletedAt.Should().Be(deletedAt);
        comment.DeletedBy.Should().Be(deletedBy);
    }
    
    [Fact]
    public void Restore_WhenNotDeleted_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
    
        var act = () => comment.Restore("user-1", note);
    
        act.Should().Throw<DomainException>();
    }
    
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Restore_WithEmptyRestoredBy_Throws(string? restoredBy)
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        var act = () => comment.Restore(restoredBy!, note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeTrue();
    }
    
    [Fact]
    public void Restore_WithNullNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        var act = () => comment.Restore("user-1", null!);
    
        act.Should().Throw<ArgumentNullException>();
        comment.IsDeleted.Should().BeTrue();
    }
    
    [Fact]
    public void Restore_WithDifferentNote_Throws()
    {
        var note = CreateNote();
        var anotherNote = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        var act = () => comment.Restore("user-1", anotherNote);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeTrue();
    }
    
    [Fact]
    public void Restore_ForDeletedNote_Throws()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
        note.Delete("user-1");
    
        var act = () => comment.Restore("user-1", note);
    
        act.Should().Throw<DomainException>();
        comment.IsDeleted.Should().BeTrue();
    }
    
    [Fact]
    public void Restore_AllowsEditingAgain()
    {
        var note = CreateNote();
        var comment = CreateComment(note: note);
        comment.Delete("user-1", note);
    
        comment.Restore("user-1", note);
        comment.UpdateContent("новое", "user-1", note);
    
        comment.Content.Should().Be("новое");
    }
    
    // ===== ApplyServerVersion =====
    
    [Fact]
    public void ApplyServerVersion_WithNextVersion_UpdatesSyncVersion()
    {
        var comment = CreateComment();

        comment.ApplyServerVersion(SyncVersion.From(1));

        comment.SyncVersion.Value.Should().Be(1);
    }

    [Fact]
    public void ApplyServerVersion_WithSequentialVersions_UpdatesSyncVersion()
    {
        var comment = CreateComment();

        for (long version = 1; version <= 5; version++)
            comment.ApplyServerVersion(SyncVersion.From(version));

        comment.ApplyServerVersion(SyncVersion.From(6));

        comment.SyncVersion.Value.Should().Be(6);
    }
    
    [Fact]
    public void ApplyServerVersion_WithNull_Throws()
    {
        var comment = CreateComment();

        var act = () => comment.ApplyServerVersion(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ApplyServerVersion_WithUnexpectedVersion_Throws(long version)
    {
        var comment = CreateComment();

        var act = () => comment.ApplyServerVersion(SyncVersion.From(version));

        act.Should().Throw<DomainException>();
        comment.SyncVersion.Value.Should().Be(0);
    }
    
    [Fact]
    public void ApplyServerVersion_WithLowerVersion_Throws()
    {
        var comment = CreateComment();

        for (long version = 1; version <= 5; version++)
            comment.ApplyServerVersion(SyncVersion.From(version));

        var act = () => comment.ApplyServerVersion(SyncVersion.From(4));

        act.Should().Throw<DomainException>();
        comment.SyncVersion.Value.Should().Be(5);
    }
}

using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.DeleteNote;
using CoMind.Application.Features.Notes.Commands.RestoreNote;
using CoMind.Application.Features.Notes.Commands.UpdateNote;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Notes;

public sealed class NotesValidatorsTests
{
    [Fact]
    public void CreateNoteValidator_ShouldPass_WhenCommandIsValid()
    {
        var validator = new CreateNoteCommandValidator();

        var result = validator.Validate(
            new CreateNoteCommand("Title", "Content"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateNoteValidator_ShouldFail_WhenTitleIsEmpty(string title)
    {
        var validator = new CreateNoteCommandValidator();

        var result = validator.Validate(
            new CreateNoteCommand(title, "Content"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Title");
    }

    [Fact]
    public void CreateNoteValidator_ShouldFail_WhenTitleExceeds200Characters()
    {
        var validator = new CreateNoteCommandValidator();

        var result = validator.Validate(
            new CreateNoteCommand(new string('a', 201), "Content"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Title");
    }

    [Fact]
    public void CreateNoteValidator_ShouldFail_WhenContentIsNull()
    {
        var validator = new CreateNoteCommandValidator();

        var result = validator.Validate(
            new CreateNoteCommand("Title", null!));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void CreateNoteValidator_ShouldAllowEmptyContent()
    {
        var validator = new CreateNoteCommandValidator();

        var result = validator.Validate(
            new CreateNoteCommand("Title", string.Empty));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateNoteValidator_ShouldPass_WhenCommandIsValid()
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(Guid.NewGuid(), "Title", "Content", null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateNoteValidator_ShouldFail_WhenNoteIdIsEmpty()
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(Guid.Empty, "Title", "Content", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void UpdateNoteValidator_ShouldFail_WhenTitleIsEmpty(string title)
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(Guid.NewGuid(), title, "Content", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Title");
    }

    [Fact]
    public void UpdateNoteValidator_ShouldFail_WhenTitleExceeds200Characters()
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(
                Guid.NewGuid(),
                new string('a', 201),
                "Content",
                null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Title");
    }

    [Fact]
    public void UpdateNoteValidator_ShouldFail_WhenContentIsNull()
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(Guid.NewGuid(), "Title", null!, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "Content");
    }

    [Fact]
    public void UpdateNoteValidator_ShouldAllowEmptyContent()
    {
        var validator = new UpdateNoteCommandValidator();

        var result = validator.Validate(
            new UpdateNoteCommand(Guid.NewGuid(), "Title", string.Empty, null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeleteNoteValidator_ShouldPass_WhenNoteIdIsValid()
    {
        var validator = new DeleteNoteCommandValidator();

        var result = validator.Validate(
            new DeleteNoteCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void DeleteNoteValidator_ShouldFail_WhenNoteIdIsEmpty()
    {
        var validator = new DeleteNoteCommandValidator();

        var result = validator.Validate(
            new DeleteNoteCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }

    [Fact]
    public void RestoreNoteValidator_ShouldPass_WhenNoteIdIsValid()
    {
        var validator = new RestoreNoteCommandValidator();

        var result = validator.Validate(
            new RestoreNoteCommand(Guid.NewGuid()));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RestoreNoteValidator_ShouldFail_WhenNoteIdIsEmpty()
    {
        var validator = new RestoreNoteCommandValidator();

        var result = validator.Validate(
            new RestoreNoteCommand(Guid.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, x => x.PropertyName == "NoteId");
    }
}

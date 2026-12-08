using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Queries.GetNotes;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Notes;

[Collection(FunctionalTestCollection.Name)]
public sealed class GetNotesTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task Handle_ShouldReturnOnlyCurrentUserNotes()
    {
        // Arrange
        var firstUserId = $"user-{Guid.NewGuid():N}";
        var secondUserId = $"user-{Guid.NewGuid():N}";

        SetUser(firstUserId);
        await Mediator.Send(new CreateNoteCommand("First note", "Content"), TestContext.Current.CancellationToken);

        SetUser(secondUserId);
        await Mediator.Send(new CreateNoteCommand("Second note", "Content"), TestContext.Current.CancellationToken);

        // Act
        SetUser(firstUserId);
        var notes = await Mediator.Send(new GetNotesQuery(), TestContext.Current.CancellationToken);

        // Assert
        var note = Assert.Single(notes);
        Assert.Equal("First note", note.Title);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyList_WhenUserHasNoNotes()
    {
        // Arrange
        SetUser($"user-{Guid.NewGuid():N}");

        // Act
        var notes = await Mediator.Send(new GetNotesQuery(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(notes);
    }
}

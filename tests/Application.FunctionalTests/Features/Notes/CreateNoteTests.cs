using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.FunctionalTests.Common;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Application.FunctionalTests.Features.Notes;

[Collection(FunctionalTestCollection.Name)]
public sealed class CreateNoteTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task Handle_ShouldCreateAndPersistNote()
    {
        // Arrange
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var command = new CreateNoteCommand(
            "Functional test note",
            "Functional test content");

        // Act
        var noteId = await Mediator.Send(command, TestContext.Current.CancellationToken);

        // Assert
        var note = await DbContext.Notes
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == noteId, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(note);
        Assert.Equal(userId, note.UserId);
    }
}

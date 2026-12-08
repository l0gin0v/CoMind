using CoMind.Application.Features.Notes.Commands.CreateNote;
using CoMind.Application.Features.Notes.Commands.UpdateNote;
using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Queries.GetTags;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Tags;

[Collection(FunctionalTestCollection.Name)]
public sealed class DeleteTagTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task DeleteTag_ShouldRejectTagAssignedToNote()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var noteId = await Mediator.Send(
            new CreateNoteCommand("Note", "Content"), ct);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Work", "#E05C4D"), ct);

        await Mediator.Send(
            new UpdateNoteCommand(noteId, "Note", "Content", tagId), ct);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Mediator.Send(new DeleteTagCommand(tagId), ct));

        var tags = await Mediator.Send(new GetTagsQuery(), ct);
        Assert.Contains(tags, tag => tag.Id == tagId);
    }

    [Fact]
    public async Task DeleteTag_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        SetUser(ownerId);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Protected", "#E05C4D"), ct);

        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(new DeleteTagCommand(tagId), ct));

        SetUser(ownerId);

        var tags = await Mediator.Send(new GetTagsQuery(), ct);
        Assert.Contains(tags, tag => tag.Id == tagId);
    }

    [Fact]
    public async Task DeleteTag_ShouldRejectMissingTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(new DeleteTagCommand(Guid.NewGuid()), ct));
    }
}

using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Commands.RestoreTag;
using CoMind.Application.Features.Tags.Commands.UpdateTag;
using CoMind.Application.Features.Tags.Queries.GetArchivedTags;
using CoMind.Application.Features.Tags.Queries.GetTags;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Tags;

[Collection(FunctionalTestCollection.Name)]
public sealed class UpdateRestoreTagTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task UpdateTag_ShouldUpdateNameAndColor()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = await Mediator.Send(
            new CreateTagCommand("Old name", "#4CAF50"), ct);

        await Mediator.Send(
            new UpdateTagCommand(tagId, "New name", "#26A69A"), ct);

        var tags = await Mediator.Send(new GetTagsQuery(), ct);
        var tag = Assert.Single(tags);

        Assert.Equal("new name", tag.Name);
        Assert.Equal("#26A69A", tag.Color);
    }

    [Fact]
    public async Task UpdateTag_ShouldAllowRemovingColor()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = await Mediator.Send(
            new CreateTagCommand("Work", "#4CAF50"), ct);

        await Mediator.Send(
            new UpdateTagCommand(tagId, "Work", null), ct);

        var tags = await Mediator.Send(new GetTagsQuery(), ct);

        Assert.Null(Assert.Single(tags).Color);
    }

    [Fact]
    public async Task UpdateTag_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        SetUser(ownerId);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Original", "#4CAF50"), ct);

        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(
                new UpdateTagCommand(tagId, "Changed", "#26A69A"), ct));

        SetUser(ownerId);

        var tags = await Mediator.Send(new GetTagsQuery(), ct);
        var tag = Assert.Single(tags);

        Assert.Equal("original", tag.Name);
        Assert.Equal("#4CAF50", tag.Color);
    }

    [Fact]
    public async Task UpdateTag_ShouldRejectMissingTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(
                new UpdateTagCommand(Guid.NewGuid(), "Name", null), ct));
    }

    [Fact]
    public async Task RestoreTag_ShouldMakeArchivedTagActive()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tagId = await Mediator.Send(
            new CreateTagCommand("Archived tag", "#4CAF50"), ct);

        await Mediator.Send(new DeleteTagCommand(tagId), ct);
        await Mediator.Send(new RestoreTagCommand(tagId), ct);

        var activeTags = await Mediator.Send(new GetTagsQuery(), ct);
        var archivedTags = await Mediator.Send(new GetArchivedTagsQuery(), ct);

        Assert.Contains(activeTags, tag => tag.Id == tagId);
        Assert.DoesNotContain(archivedTags, tag => tag.Id == tagId);
    }

    [Fact]
    public async Task RestoreTag_ShouldRejectAnotherUsersRequest()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = $"user-{Guid.NewGuid():N}";
        SetUser(ownerId);

        var tagId = await Mediator.Send(
            new CreateTagCommand("Archived tag", "#4CAF50"), ct);

        await Mediator.Send(new DeleteTagCommand(tagId), ct);

        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Mediator.Send(new RestoreTagCommand(tagId), ct));

        SetUser(ownerId);

        var activeTags = await Mediator.Send(new GetTagsQuery(), ct);
        var archivedTags = await Mediator.Send(new GetArchivedTagsQuery(), ct);

        Assert.DoesNotContain(activeTags, tag => tag.Id == tagId);
        Assert.Contains(archivedTags, tag => tag.Id == tagId);
    }

    [Fact]
    public async Task RestoreTag_ShouldRejectMissingTag()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Mediator.Send(new RestoreTagCommand(Guid.NewGuid()), ct));
    }
}

using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Queries.GetArchivedTags;
using CoMind.Application.Features.Tags.Queries.GetTags;
using CoMind.Application.FunctionalTests.Common;

namespace CoMind.Application.FunctionalTests.Features.Tags;

[Collection(FunctionalTestCollection.Name)]
public sealed class GetTagsTests(PostgresDatabaseFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact]
    public async Task GetTags_ShouldReturnOnlyActiveTagsOfCurrentUser()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var activeTagId = await Mediator.Send(
            new CreateTagCommand("Active", "#4CAF50"), ct);

        var archivedTagId = await Mediator.Send(
            new CreateTagCommand("Archived", "#26A69A"), ct);

        await Mediator.Send(new DeleteTagCommand(archivedTagId), ct);

        SetUser($"user-{Guid.NewGuid():N}");
        await Mediator.Send(
            new CreateTagCommand("Other user's tag", "#5C6BC0"), ct);

        SetUser(userId);
        var tags = await Mediator.Send(new GetTagsQuery(), ct);

        var tag = Assert.Single(tags);
        Assert.Equal(activeTagId, tag.Id);
        Assert.Equal("active", tag.Name);
    }

    [Fact]
    public async Task GetArchivedTags_ShouldReturnOnlyArchivedTagsOfCurrentUser()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = $"user-{Guid.NewGuid():N}";
        SetUser(userId);

        var activeTagId = await Mediator.Send(
            new CreateTagCommand("Active", "#4CAF50"), ct);

        var archivedTagId = await Mediator.Send(
            new CreateTagCommand("Archived", "#26A69A"), ct);

        await Mediator.Send(new DeleteTagCommand(archivedTagId), ct);

        SetUser($"user-{Guid.NewGuid():N}");
        await Mediator.Send(
            new CreateTagCommand("Other user's tag", "#5C6BC0"), ct);

        SetUser(userId);
        var tags = await Mediator.Send(new GetArchivedTagsQuery(), ct);

        var tag = Assert.Single(tags);
        Assert.Equal(archivedTagId, tag.Id);
        Assert.Equal("archived", tag.Name);
        Assert.DoesNotContain(tags, x => x.Id == activeTagId);
    }

    [Fact]
    public async Task GetTags_ShouldReturnEmptyList_WhenUserHasNoTags()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tags = await Mediator.Send(new GetTagsQuery(), ct);

        Assert.Empty(tags);
    }

    [Fact]
    public async Task GetArchivedTags_ShouldReturnEmptyList_WhenUserHasNoArchivedTags()
    {
        var ct = TestContext.Current.CancellationToken;
        SetUser($"user-{Guid.NewGuid():N}");

        var tags = await Mediator.Send(new GetArchivedTagsQuery(), ct);

        Assert.Empty(tags);
    }
}

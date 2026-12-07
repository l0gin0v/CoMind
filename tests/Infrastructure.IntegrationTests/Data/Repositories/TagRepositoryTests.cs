using CoMind.Domain.Entities;
using CoMind.Infrastructure.Data;
using CoMind.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.IntegrationTests.Data.Repositories;

[Collection(PostgresDatabaseCollection.Name)]
public sealed class TagRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static readonly CancellationToken CancellationToken =
        TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddAsync_ShouldPersistTag()
    {
        var tag = CreateTag();

        await using (var context = new ApplicationDbContext(fixture.CreateDbContextOptions()))
        {
            var repository = new TagRepository(context);

            await repository.AddAsync(tag, CancellationToken);
            await context.SaveChangesAsync(CancellationToken);
        }

        await using var verificationContext =
            new ApplicationDbContext(fixture.CreateDbContextOptions());

        var savedTag = await verificationContext.Tags
            .SingleOrDefaultAsync(t => t.Id == tag.Id, CancellationToken);

        Assert.NotNull(savedTag);
        Assert.Equal(tag.Name.Value, savedTag.Name.Value);
        Assert.Equal(tag.UserId, savedTag.UserId);
        Assert.Null(savedTag.Color);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnTag_WhenItExists()
    {
        var tag = CreateTag();
        await SeedTagAsync(tag);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.GetByIdAsync(tag.Id, CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(tag.Id, result.Id);
        Assert.Equal(tag.Name.Value, result.Name.Value);
        Assert.Equal(tag.UserId, result.UserId);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenTagDoesNotExist()
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnOnlyTagsOfRequestedUser()
    {
        var userId = NewUserId();
        var anotherUserId = NewUserId();

        var firstTag = CreateTag(userId);
        var secondTag = CreateTag(userId);
        var anotherUsersTag = CreateTag(anotherUserId);

        await SeedTagsAsync(firstTag, secondTag, anotherUsersTag);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.GetByUserIdAsync(userId, CancellationToken);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, t => t.Id == firstTag.Id);
        Assert.Contains(result, t => t.Id == secondTag.Id);
        Assert.DoesNotContain(result, t => t.Id == anotherUsersTag.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldReturnEmptyList_WhenUserHasNoTags()
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.GetByUserIdAsync(NewUserId(), CancellationToken);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ShouldIncludeArchivedTags()
    {
        var tag = CreateTag();
        tag.Delete(tag.UserId);

        await SeedTagAsync(tag);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.GetByUserIdAsync(tag.UserId, CancellationToken);

        var archivedTag = Assert.Single(result);
        Assert.Equal(tag.Id, archivedTag.Id);
        Assert.True(archivedTag.IsDeleted);
    }

    [Fact]
    public async Task HasNotesAsync_ShouldReturnTrue_WhenTagIsAssignedToNote()
    {
        var tag = CreateTag();
        var note = Note.Create(tag.UserId, "Test note", "Test content");
        note.AssignTag(tag);

        await using (var context = new ApplicationDbContext(fixture.CreateDbContextOptions()))
        {
            await context.Tags.AddAsync(tag, CancellationToken);
            await context.Notes.AddAsync(note, CancellationToken);
            await context.SaveChangesAsync(CancellationToken);
        }

        await using var verificationContext =
            new ApplicationDbContext(fixture.CreateDbContextOptions());

        var repository = new TagRepository(verificationContext);

        var result = await repository.HasNotesAsync(tag.Id, CancellationToken);

        Assert.True(result);
    }

    [Fact]
    public async Task HasNotesAsync_ShouldReturnFalse_WhenTagIsNotAssignedToAnyNote()
    {
        var tag = CreateTag();
        await SeedTagAsync(tag);

        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());
        var repository = new TagRepository(context);

        var result = await repository.HasNotesAsync(tag.Id, CancellationToken);

        Assert.False(result);
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        var tag = CreateTag();
        await SeedTagAsync(tag);

        await using (var context = new ApplicationDbContext(fixture.CreateDbContextOptions()))
        {
            var repository = new TagRepository(context);
            var loadedTag = await repository.GetByIdAsync(tag.Id, CancellationToken);

            Assert.NotNull(loadedTag);

            loadedTag.Rename("Updated tag");
            repository.Update(loadedTag);

            await context.SaveChangesAsync(CancellationToken);
        }

        await using var verificationContext =
            new ApplicationDbContext(fixture.CreateDbContextOptions());

        var updatedTag = await verificationContext.Tags
            .SingleAsync(t => t.Id == tag.Id, CancellationToken);

        Assert.Equal("updated tag", updatedTag.Name.Value);
    }

    private async Task SeedTagAsync(Tag tag)
    {
        await SeedTagsAsync(tag);
    }

    private async Task SeedTagsAsync(params Tag[] tags)
    {
        await using var context = new ApplicationDbContext(fixture.CreateDbContextOptions());

        await context.Tags.AddRangeAsync(tags, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
    }

    private static Tag CreateTag(string? userId = null)
    {
        return Tag.Create(userId ?? NewUserId(), "Test tag");
    }

    private static string NewUserId() => $"user-{Guid.NewGuid():N}";
}

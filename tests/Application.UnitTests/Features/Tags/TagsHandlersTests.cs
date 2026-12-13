using Ardalis.GuardClauses;
using CoMind.Application.Common.Interfaces;
using CoMind.Application.Features.Tags.Commands.CreateTag;
using CoMind.Application.Features.Tags.Commands.DeleteTag;
using CoMind.Application.Features.Tags.Commands.RestoreTag;
using CoMind.Application.Features.Tags.Commands.UpdateTag;
using CoMind.Application.Features.Tags.Queries;
using CoMind.Application.Features.Tags.Queries.GetArchivedTags;
using CoMind.Application.Features.Tags.Queries.GetTags;
using CoMind.Domain.Entities;
using CoMind.Domain.Exceptions;
using Moq;
using Shouldly;
using Xunit;

namespace CoMind.Application.UnitTests.Features.Tags;

public sealed class TagsHandlersTests
{
    private const string UserId = "user-123";
    private const string OtherUserId = "other-user";
    private const string ValidColor = "#4CAF50";

    private readonly Mock<ITagRepository> _tagRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUser> _user = new();

    public TagsHandlersTests()
    {
        _user.SetupGet(x => x.Id).Returns(UserId);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    private Tag CreateTag(string? userId = null, string name = "test-tag")
    {
        return Tag.Create(
            userId ?? UserId,
            name,
            CoMind.Domain.ValueObjects.Color.From(ValidColor));
    }

    // Create

    [Fact]
    public async Task CreateTag_ShouldCreateAndSaveTag()
    {
        Tag? addedTag = null;

        _tagRepository
            .Setup(x => x.AddAsync(
                It.IsAny<Tag>(),
                It.IsAny<CancellationToken>()))
            .Callback<Tag, CancellationToken>((tag, _) => addedTag = tag)
            .Returns(Task.CompletedTask);

        var handler = new CreateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        var result = await handler.Handle(
            new CreateTagCommand("  My Tag  ", ValidColor),
            CancellationToken.None);

        addedTag.ShouldNotBeNull();
        result.ShouldBe(addedTag.Id);
        addedTag.Name.Value.ShouldBe("my tag");

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateTag_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns((string?)null);

        var handler = new CreateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new CreateTagCommand("test", ValidColor),
                CancellationToken.None));

        _tagRepository.Verify(
            x => x.AddAsync(It.IsAny<Tag>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Delete

    [Fact]
    public async Task DeleteTag_ShouldDeleteAndSaveTag()
    {
        var tag = CreateTag();

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        _tagRepository
            .Setup(x => x.HasNotesAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new DeleteTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new DeleteTagCommand(tag.Id),
            CancellationToken.None);

        tag.IsDeleted.ShouldBeTrue();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteTag_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns(" ");

        var handler = new DeleteTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new DeleteTagCommand(Guid.NewGuid()),
                CancellationToken.None));

        _tagRepository.Verify(
            x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteTag_ShouldThrow_WhenTagDoesNotExist()
    {
        _tagRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tag?)null);

        var handler = new DeleteTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(
                new DeleteTagCommand(Guid.NewGuid()),
                CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteTag_ShouldThrow_WhenTagBelongsToAnotherUser()
    {
        var tag = CreateTag(OtherUserId);

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new DeleteTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new DeleteTagCommand(tag.Id),
                CancellationToken.None));

        _tagRepository.Verify(
            x => x.HasNotesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteTag_ShouldThrow_WhenTagHasNotes()
    {
        var tag = CreateTag();

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        _tagRepository
            .Setup(x => x.HasNotesAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new DeleteTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<InvalidOperationException>(
            () => handler.Handle(
                new DeleteTagCommand(tag.Id),
                CancellationToken.None));

        tag.IsDeleted.ShouldBeFalse();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Restore

    [Fact]
    public async Task RestoreTag_ShouldRestoreAndSaveTag()
    {
        var tag = CreateTag();
        tag.Delete(UserId);

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new RestoreTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new RestoreTagCommand(tag.Id),
            CancellationToken.None);

        tag.IsDeleted.ShouldBeFalse();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RestoreTag_ShouldThrow_WhenTagDoesNotExist()
    {
        _tagRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tag?)null);

        var handler = new RestoreTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(
                new RestoreTagCommand(Guid.NewGuid()),
                CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RestoreTag_ShouldThrow_WhenTagBelongsToAnotherUser()
    {
        var tag = CreateTag(OtherUserId);
        tag.Delete(OtherUserId);

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new RestoreTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new RestoreTagCommand(tag.Id),
                CancellationToken.None));

        tag.IsDeleted.ShouldBeTrue();

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Update

    [Fact]
    public async Task UpdateTag_ShouldUpdateAndSaveTag()
    {
        var tag = CreateTag();

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateTagCommand(tag.Id, "Updated Tag", ValidColor),
            CancellationToken.None);

        tag.Name.Value.ShouldBe("updated tag");
        tag.Color!.Code.ShouldBe(ValidColor);

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateTag_ShouldAllowRemovingColor()
    {
        var tag = CreateTag();

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await handler.Handle(
            new UpdateTagCommand(tag.Id, "Updated Tag", null),
            CancellationToken.None);

        tag.Color.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateTag_ShouldThrow_WhenTagDoesNotExist()
    {
        _tagRepository
            .Setup(x => x.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tag?)null);

        var handler = new UpdateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(
                new UpdateTagCommand(Guid.NewGuid(), "Updated", null),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdateTag_ShouldThrow_WhenTagBelongsToAnotherUser()
    {
        var tag = CreateTag(OtherUserId);

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new UpdateTagCommand(tag.Id, "Updated", null),
                CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateTag_ShouldThrow_WhenTagIsDeleted()
    {
        var tag = CreateTag();
        tag.Delete(UserId);

        _tagRepository
            .Setup(x => x.GetByIdAsync(tag.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tag);

        var handler = new UpdateTagCommandHandler(
            _tagRepository.Object,
            _unitOfWork.Object,
            _user.Object);

        await Should.ThrowAsync<DomainException>(
            () => handler.Handle(
                new UpdateTagCommand(tag.Id, "Updated", null),
                CancellationToken.None));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // Queries

    [Fact]
    public async Task GetTags_ShouldReturnOnlyActiveTags()
    {
        var activeTag = CreateTag(name: "active");
        var deletedTag = CreateTag(name: "deleted");
        deletedTag.Delete(UserId);

        _tagRepository
            .Setup(x => x.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { activeTag, deletedTag });

        var handler = new GetTagsQueryHandler(
            _tagRepository.Object,
            _user.Object);

        var result = await handler.Handle(
            new GetTagsQuery(),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(activeTag.Id);
        result[0].Name.ShouldBe(activeTag.Name.Value);
    }

    [Fact]
    public async Task GetArchivedTags_ShouldReturnOnlyDeletedTags()
    {
        var activeTag = CreateTag(name: "active");
        var deletedTag = CreateTag(name: "deleted");
        deletedTag.Delete(UserId);

        _tagRepository
            .Setup(x => x.GetByUserIdAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { activeTag, deletedTag });

        var handler = new GetArchivedTagsQueryHandler(
            _tagRepository.Object,
            _user.Object);

        var result = await handler.Handle(
            new GetArchivedTagsQuery(),
            CancellationToken.None);

        result.Count.ShouldBe(1);
        result[0].Id.ShouldBe(deletedTag.Id);
        result[0].Name.ShouldBe(deletedTag.Name.Value);
    }

    [Fact]
    public async Task GetTags_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns((string?)null);

        var handler = new GetTagsQueryHandler(
            _tagRepository.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new GetTagsQuery(),
                CancellationToken.None));

        _tagRepository.Verify(
            x => x.GetByUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetArchivedTags_ShouldThrow_WhenUserIsNotAuthenticated()
    {
        _user.SetupGet(x => x.Id).Returns(" ");

        var handler = new GetArchivedTagsQueryHandler(
            _tagRepository.Object,
            _user.Object);

        await Should.ThrowAsync<UnauthorizedAccessException>(
            () => handler.Handle(
                new GetArchivedTagsQuery(),
                CancellationToken.None));

        _tagRepository.Verify(
            x => x.GetByUserIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

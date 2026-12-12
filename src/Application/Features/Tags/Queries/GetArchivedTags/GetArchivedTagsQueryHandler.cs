namespace CoMind.Application.Features.Tags.Queries.GetArchivedTags;

public sealed class GetArchivedTagsQueryHandler(
    ITagRepository tagRepository,
    IUser user)
    : IRequestHandler<GetArchivedTagsQuery, IReadOnlyList<TagDto>>
{
    public async Task<IReadOnlyList<TagDto>> Handle(
        GetArchivedTagsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = user.Id;

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException();

        var tags = await tagRepository.GetByUserIdAsync(
            userId,
            cancellationToken);

        return tags
            .Where(tag => tag.IsDeleted)
            .Select(tag => new TagDto(
                tag.Id,
                tag.Name.Value,
                tag.Color?.Code,
                tag.SyncVersion.Value,
                tag.CreatedAt,
                tag.CreatedBy,
                tag.UpdatedAt,
                tag.UpdatedBy,
                tag.DeletedAt,
                tag.DeletedBy))
            .ToList();
    }
}

namespace CoMind.Application.Features.Tags.Queries.GetArchivedTags;

public sealed record GetArchivedTagsQuery
    : IRequest<IReadOnlyList<TagDto>>;

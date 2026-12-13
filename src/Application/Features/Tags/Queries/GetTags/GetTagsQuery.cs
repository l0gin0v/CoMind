namespace CoMind.Application.Features.Tags.Queries.GetTags;

public sealed record GetTagsQuery : IRequest<IReadOnlyList<TagDto>>;

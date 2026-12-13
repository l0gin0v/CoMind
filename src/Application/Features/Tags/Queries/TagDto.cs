namespace CoMind.Application.Features.Tags.Queries;

public sealed record TagDto(
    Guid Id,
    string Name,
    string? Color,
    long SyncVersion,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? DeletedAt,
    string? DeletedBy);

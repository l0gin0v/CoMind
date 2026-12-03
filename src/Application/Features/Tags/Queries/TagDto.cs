namespace CoMind.Application.Features.Tags.Queries;

public sealed record TagDto(
    Guid Id,
    string Name,
    string? Color,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

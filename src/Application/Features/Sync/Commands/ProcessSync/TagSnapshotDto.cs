namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record TagSnapshotDto(
    string Name,
    string? Color,
    bool IsDeleted,
    DateTimeOffset CreatedAt,
    string? CreatedBy,
    DateTimeOffset UpdatedAt,
    string? UpdatedBy,
    DateTimeOffset? DeletedAt,
    string? DeletedBy);

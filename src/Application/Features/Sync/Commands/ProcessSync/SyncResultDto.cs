namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record SyncResultDto(
    Guid OperationId,
    SyncResultStatus Status,
    long? ServerVersion,
    string? ErrorCode,
    string? ErrorMessage);

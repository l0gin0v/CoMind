using CoMind.Application.Features.Sync.Commands.ProcessSync;

namespace CoMind.Application.Features.Sync.Models;

public sealed record ProcessedSyncOperationRecord(
    Guid OperationId,
    string UserId,
    string PayloadHash,
    SyncResultStatus Status,
    long? ServerVersion,
    string? ErrorCode,
    string? ErrorMessage,
    DateTimeOffset ProcessedAt);

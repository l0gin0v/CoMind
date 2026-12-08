using CoMind.Domain.Enums;

namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed record SyncOperationDto(
    Guid OperationId,
    Guid EntityId,
    SyncEntityType EntityType,
    OperationType OperationType,
    long BaseVersion,
    SyncSnapshotDto Snapshot);

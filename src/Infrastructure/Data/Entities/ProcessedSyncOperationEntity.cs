using CoMind.Application.Features.Sync.Commands.ProcessSync;

namespace CoMind.Infrastructure.Data.Entities;

public sealed class ProcessedSyncOperationEntity
{
    public Guid OperationId { get; set; }

    public required string UserId { get; set; }

    public required string PayloadHash { get; set; }

    public SyncResultStatus Status { get; set; }

    public long? ServerVersion { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTimeOffset ProcessedAt { get; set; }
}

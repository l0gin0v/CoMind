using CoMind.Application.Features.Sync.Models;

namespace CoMind.Application.Features.Sync.Interfaces;

public interface IProcessedSyncOperationRepository
{
    Task<ProcessedSyncOperationRecord?> GetByOperationIdAsync(
        Guid operationId,
        CancellationToken cancellationToken);

    Task AddAsync(
        ProcessedSyncOperationRecord operation,
        CancellationToken cancellationToken);
}

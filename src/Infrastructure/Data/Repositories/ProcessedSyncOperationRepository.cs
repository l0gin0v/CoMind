using CoMind.Application.Features.Sync.Interfaces;
using CoMind.Application.Features.Sync.Models;
using CoMind.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoMind.Infrastructure.Data.Repositories;

public sealed class ProcessedSyncOperationRepository(
    ApplicationDbContext context) : IProcessedSyncOperationRepository
{
    public async Task<ProcessedSyncOperationRecord?> GetByOperationIdAsync(
        Guid operationId,
        CancellationToken cancellationToken)
    {
        var entity = await context.ProcessedSyncOperations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.OperationId == operationId,
                cancellationToken);

        return entity is null ? null : ToRecord(entity);
    }

    public async Task AddAsync(
        ProcessedSyncOperationRecord operation,
        CancellationToken cancellationToken)
    {
        var entity = new ProcessedSyncOperationEntity
        {
            OperationId = operation.OperationId,
            UserId = operation.UserId,
            PayloadHash = operation.PayloadHash,
            Status = operation.Status,
            ServerVersion = operation.ServerVersion,
            ErrorCode = operation.ErrorCode,
            ErrorMessage = operation.ErrorMessage,
            ProcessedAt = operation.ProcessedAt
        };

        await context.ProcessedSyncOperations.AddAsync(
            entity,
            cancellationToken);
    }

    private static ProcessedSyncOperationRecord ToRecord(
        ProcessedSyncOperationEntity entity)
    {
        return new ProcessedSyncOperationRecord(
            entity.OperationId,
            entity.UserId,
            entity.PayloadHash,
            entity.Status,
            entity.ServerVersion,
            entity.ErrorCode,
            entity.ErrorMessage,
            entity.ProcessedAt);
    }
}

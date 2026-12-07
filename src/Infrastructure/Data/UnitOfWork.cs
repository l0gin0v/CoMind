using CoMind.Application.Features.Sync.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CoMind.Infrastructure.Data;

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return context.SaveChangesAsync(cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            var strategy = context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    var result = await action(cancellationToken);

                    await context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    return result;
                }
                catch
                {
                    try
                    {
                        await transaction.RollbackAsync(CancellationToken.None);
                    }
                    finally
                    {
                        context.ChangeTracker.Clear();
                    }

                    throw;
                }
            });
        }
        catch (DbUpdateException exception)
            when (IsProcessedOperationDuplicate(exception))
        {
            throw new DuplicateProcessedSyncOperationException();
        }
    }

    private static bool IsProcessedOperationDuplicate(
        DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "PK_ProcessedSyncOperations"
        };
    }
}

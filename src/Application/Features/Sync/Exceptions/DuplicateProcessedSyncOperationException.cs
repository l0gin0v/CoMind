namespace CoMind.Application.Features.Sync.Exceptions;

public sealed class DuplicateProcessedSyncOperationException()
    : Exception("A processed sync operation with the same OperationId already exists.");

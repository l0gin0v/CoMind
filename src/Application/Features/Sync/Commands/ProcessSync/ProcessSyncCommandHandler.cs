using System.Security.Cryptography;
using System.Text;
using CoMind.Application.Features.Sync.Exceptions;
using CoMind.Application.Features.Sync.Interfaces;
using CoMind.Application.Features.Sync.Models;
using CoMind.Domain.Enums;
using CoMind.Domain.Exceptions;

namespace CoMind.Application.Features.Sync.Commands.ProcessSync;

public sealed class ProcessSyncCommandHandler(
    INoteRepository notes,
    ITagRepository tags,
    ICommentRepository comments,
    IProcessedSyncOperationRepository processedOperations,
    IUnitOfWork unitOfWork,
    IUser user)
    : IRequestHandler<ProcessSyncCommand, SyncResponseDto>
{
    private const int MaxBatchSize = 100;

    public async Task<SyncResponseDto> Handle(
        ProcessSyncCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Request);
        
        var userId = user.Id?.Trim();

        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("Authenticated user is required.");

        var operations = request.Request.Operations;

        if (operations is null || operations.Count == 0)
            throw new ArgumentException("Sync batch cannot be empty.");

        if (operations.Count > MaxBatchSize)
            throw new ArgumentException(
                $"Sync batch cannot contain more than {MaxBatchSize} operations.");

        if (operations.Any(x => x is null))
            throw new ArgumentException("Sync batch contains a null operation.");

        if (operations.Select(x => x.OperationId).Distinct().Count()
            != operations.Count)
        {
            throw new ArgumentException(
                "Sync batch contains duplicate operation IDs.");
        }

        var results = new List<SyncResultDto>(operations.Count);

        foreach (var operation in operations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await ProcessOperationAsync(
                operation,
                userId,
                cancellationToken);

            results.Add(result);
        }

        return new SyncResponseDto(results);
    }


    
    
    private async Task<SyncResultDto> ProcessOperationAsync(
        SyncOperationDto operation,
        string userId,
        CancellationToken cancellationToken)
    {
        var payloadHash = CalculatePayloadHash(operation);

        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existing = await processedOperations.GetByOperationIdAsync(
                    operation.OperationId,
                    ct);

                if (existing is not null)
                    return GetExistingResult(existing, userId, payloadHash);

                SyncResultDto result;

                try
                {
                    result = await ApplyOperationAsync(operation, userId, ct);
                }
                catch (DomainException ex)
                {
                    throw new OperationRejectedException(
                        "DomainRuleViolation",
                        "The operation violates a domain rule.",
                        ex);
                }
                catch (ArgumentException ex)
                {
                    throw new OperationRejectedException(
                        "InvalidOperation",
                        "The operation contains invalid data.",
                        ex);
                }

                await processedOperations.AddAsync(
                    CreateProcessedRecord(operation, userId, payloadHash, result),
                    ct);

                return result;
            }, cancellationToken);
        }
        catch (DuplicateProcessedSyncOperationException)
        {
            var existing = await processedOperations.GetByOperationIdAsync(
                operation.OperationId,
                cancellationToken);

            if (existing is null)
                throw;

            return GetExistingResult(existing, userId, payloadHash);
        }
        catch (DbUpdateConcurrencyException)
        {
            var serverVersion = await GetCurrentServerVersionAsync(
                operation,
                cancellationToken);

            if (serverVersion is null)
            {
                return await PersistRejectedAsync(
                    operation,
                    userId,
                    payloadHash,
                    "ConcurrencyConflict",
                    "The entity changed or became unavailable during processing.",
                    cancellationToken);
            }

            return await PersistConflictAsync(
                operation,
                userId,
                payloadHash,
                serverVersion.Value,
                cancellationToken);
        }
        catch (OperationRejectedException ex)
        {
            return await PersistRejectedAsync(
                operation,
                userId,
                payloadHash,
                ex.ErrorCode,
                ex.Message,
                cancellationToken);
        }
    }
    
    private async Task<SyncResultDto> ApplyOperationAsync(
        SyncOperationDto operation,
        string userId,
        CancellationToken ct)
    {
        if (operation.OperationId == Guid.Empty ||
            operation.EntityId == Guid.Empty ||
            operation.BaseVersion < 0 ||
            !Enum.IsDefined(operation.EntityType) ||
            !Enum.IsDefined(operation.OperationType) ||
            operation.Snapshot is null)
        {
            return Rejected(operation.OperationId, "InvalidOperation",
                "Operation metadata is invalid.");
        }

        return operation.EntityType switch
        {
            SyncEntityType.Note => await ApplyNoteAsync(operation, userId, ct),
            SyncEntityType.Tag => await ApplyTagAsync(operation, userId, ct),
            SyncEntityType.Comment => await ApplyCommentAsync(operation, userId, ct),
            _ => Rejected(operation.OperationId, "UnsupportedEntityType",
                "Entity type is not supported.")
        };
    }

    private async Task<SyncResultDto> ApplyNoteAsync(
        SyncOperationDto operation,
        string userId,
        CancellationToken ct)
    {
        if (operation.Snapshot.Note is not { } snapshot ||
            operation.Snapshot.Tag is not null ||
            operation.Snapshot.Comment is not null)
        {
            return InvalidSnapshot(operation);
        }

        if (operation.OperationType == OperationType.Create)
        {
            if (operation.BaseVersion != 0 || snapshot.IsDeleted)
                return InvalidCreate(operation);

            var existing = await notes.GetByIdAsync(operation.EntityId, ct);

            if (existing is not null)
                return Rejected(operation.OperationId, "EntityAlreadyExists",
                    "The note already exists.");

            var note = Note.Create(
                userId,
                snapshot.Title,
                snapshot.Content,
                operation.EntityId);

            await ApplyNoteTagAsync(note, snapshot.TagId, userId, ct);
            await notes.AddAsync(note, ct);

            note.ApplyServerVersion(SyncVersion.From(1));

            return Applied(operation.OperationId, 1);
        }

        var current = await notes.GetByIdAsync(operation.EntityId, ct);

        if (current is null)
            return EntityNotFound(operation);

        if (!IsOwner(current.UserId, userId))
            return Forbidden(operation);

        if (current.SyncVersion.Value != operation.BaseVersion)
            return Conflict(operation, current.SyncVersion.Value);

        if (operation.OperationType == OperationType.Delete)
        {
            if (!snapshot.IsDeleted || current.IsDeleted)
                return InvalidDeletion(operation);

            current.Delete(userId);
        }
        else if (operation.OperationType != OperationType.Update)
            return Rejected(
                operation.OperationId,
                "UnsupportedOperationType",
                "Operation type is not supported.");
        else
        {
            if (snapshot.IsDeleted)
                return InvalidDeletion(operation);

            if (current.IsDeleted)
                current.Restore(userId);

            if (current.Title.Value != snapshot.Title)
                current.UpdateTitle(snapshot.Title);

            if (current.Content.Markdown != snapshot.Content)
                current.UpdateContent(snapshot.Content);

            await ApplyNoteTagAsync(current, snapshot.TagId, userId, ct);
        }

        current.ApplyServerVersion(current.SyncVersion.Increment());

        return Applied(
            operation.OperationId,
            current.SyncVersion.Value);
    }

    private async Task ApplyNoteTagAsync(
        Note note,
        Guid? requestedTagId,
        string userId,
        CancellationToken ct)
    {
        if (note.TagId == requestedTagId)
            return;

        if (requestedTagId is null)
        {
            note.RemoveTag();
            return;
        }

        var tag = await tags.GetByIdAsync(requestedTagId.Value, ct);

        if (tag is null)
            throw new DomainException("Tag does not exist.");
        
        if (tag.IsDeleted)
            throw new DomainException("Deleted tag cannot be assigned.");

        if (!IsOwner(tag.UserId, userId))
            throw new DomainException("Tag belongs to another user.");

        note.AssignTag(tag);
    }

    private async Task<SyncResultDto> ApplyTagAsync(
        SyncOperationDto operation,
        string userId,
        CancellationToken ct)
    {
        if (operation.Snapshot.Tag is not { } snapshot ||
            operation.Snapshot.Note is not null ||
            operation.Snapshot.Comment is not null)
        {
            return InvalidSnapshot(operation);
        }

        if (operation.OperationType == OperationType.Create)
        {
            if (operation.BaseVersion != 0 || snapshot.IsDeleted)
                return InvalidCreate(operation);

            var existing = await tags.GetByIdAsync(operation.EntityId, ct);

            if (existing is not null)
                return Rejected(operation.OperationId, "EntityAlreadyExists",
                    "The tag already exists.");

            var color = snapshot.Color is null
                ? null
                : Color.From(snapshot.Color);
            
            var tag = Tag.Create(
                userId,
                snapshot.Name,
                color,
                operation.EntityId);

            await tags.AddAsync(tag, ct);

            tag.ApplyServerVersion(SyncVersion.From(1));

            return Applied(operation.OperationId, 1);
        }

        var current = await tags.GetByIdAsync(operation.EntityId, ct);

        if (current is null)
            return EntityNotFound(operation);

        if (!IsOwner(current.UserId, userId))
            return Forbidden(operation);

        if (current.SyncVersion.Value != operation.BaseVersion)
            return Conflict(operation, current.SyncVersion.Value);

        if (operation.OperationType == OperationType.Delete)
        {
            if (!snapshot.IsDeleted || current.IsDeleted)
                return InvalidDeletion(operation);

            if (await tags.HasNotesAsync(current.Id, ct))
            {
                return Rejected(operation.OperationId, "TagInUse",
                    "The tag cannot be deleted while it is assigned to notes.");
            }

            current.Delete(userId);
        }
        else if (operation.OperationType != OperationType.Update)
            return Rejected(
                operation.OperationId,
                "UnsupportedOperationType",
                "Operation type is not supported.");
        else
        {
            if (snapshot.IsDeleted)
                return InvalidDeletion(operation);

            if (current.IsDeleted)
                current.Restore(userId);

            var name = TagName.Create(snapshot.Name);
            var color = snapshot.Color is null ? null : Color.From(snapshot.Color);

            if (!current.Name.Equals(name) ||
                !Equals(current.Color, color))
            {
                current.Update(snapshot.Name, color);
            }
        }

        current.ApplyServerVersion(current.SyncVersion.Increment());

        return Applied(
            operation.OperationId,
            current.SyncVersion.Value);
    }

    private async Task<SyncResultDto> ApplyCommentAsync(
        SyncOperationDto operation,
        string userId,
        CancellationToken ct)
    {
        if (operation.Snapshot.Comment is not { } snapshot ||
            operation.Snapshot.Note is not null ||
            operation.Snapshot.Tag is not null)
        {
            return InvalidSnapshot(operation);
        }

        if (operation.OperationType == OperationType.Create)
        {
            if (operation.BaseVersion != 0 || snapshot.IsDeleted)
                return InvalidCreate(operation);

            if (!IsOwner(snapshot.AuthorId, userId))
                return Forbidden(operation);

            var existing = await comments.GetByIdAsync(operation.EntityId, ct);

            if (existing is not null)
                return Rejected(operation.OperationId, "EntityAlreadyExists",
                    "The comment already exists.");

            var note = await notes.GetByIdAsync(snapshot.NoteId, ct);

            if (note is null)
                return Rejected(operation.OperationId, "ParentNoteNotFound",
                    "The parent note does not exist.");

            if (!IsOwner(note.UserId, userId))
                return Forbidden(operation);

            var comment = Comment.Create(
                note,
                userId,
                snapshot.Content,
                operation.EntityId);

            await comments.AddAsync(comment, ct);

            comment.ApplyServerVersion(SyncVersion.From(1));

            return Applied(operation.OperationId, 1);
        }

        var current = await comments.GetByIdAsync(operation.EntityId, ct);

        if (current is null)
            return EntityNotFound(operation);

        if (!IsOwner(current.AuthorId, userId))
            return Forbidden(operation);

        if (current.SyncVersion.Value != operation.BaseVersion)
            return Conflict(operation, current.SyncVersion.Value);

        if (snapshot.NoteId != current.NoteId ||
            !IsOwner(snapshot.AuthorId, current.AuthorId))
        {
            return Rejected(operation.OperationId, "ImmutableFieldChanged",
                "Comment author and parent note cannot be changed.");
        }

        var parentNote = await notes.GetByIdAsync(current.NoteId, ct);

        if (parentNote is null || parentNote.IsDeleted)
        {
            return Rejected(operation.OperationId, "ParentNoteUnavailable",
                "Comments cannot be changed when the parent note is unavailable.");
        }

        if (operation.OperationType == OperationType.Delete)
        {
            if (!snapshot.IsDeleted || current.IsDeleted)
                return InvalidDeletion(operation);

            current.Delete(userId, parentNote);
        }
        else if (operation.OperationType != OperationType.Update)
            return Rejected(
                operation.OperationId,
                "UnsupportedOperationType",
                "Operation type is not supported.");
        else
        {
            if (snapshot.IsDeleted)
                return InvalidDeletion(operation);

            if (current.IsDeleted)
                current.Restore(userId, parentNote);

            if (current.Content != snapshot.Content)
                current.UpdateContent(snapshot.Content, userId, parentNote);
        }

        current.ApplyServerVersion(current.SyncVersion.Increment());

        return Applied(
            operation.OperationId,
            current.SyncVersion.Value);
    }

    
    private static string CalculatePayloadHash(SyncOperationDto operation)
    {
        using var stream = new MemoryStream();

        using (var writer = new BinaryWriter(
                   stream,
                   Encoding.UTF8,
                   leaveOpen: true))
        {
            writer.Write((byte)1);
            writer.Write(operation.EntityId.ToByteArray());
            writer.Write((int)operation.EntityType);
            writer.Write((int)operation.OperationType);
            writer.Write(operation.BaseVersion);

            var snapshot = operation.Snapshot;

            writer.Write(snapshot is not null);

            if (snapshot is not null)
            {
                WriteNoteSnapshot(writer, snapshot.Note);
                WriteTagSnapshot(writer, snapshot.Tag);
                WriteCommentSnapshot(writer, snapshot.Comment);
            }
        }

        return Convert.ToHexString(
            SHA256.HashData(stream.ToArray()));
    }

    private static SyncResultDto GetExistingResult(
        ProcessedSyncOperationRecord existing,
        string userId,
        string payloadHash)
    {
        if (!string.Equals(existing.UserId, userId, StringComparison.Ordinal) ||
            !string.Equals(existing.PayloadHash, payloadHash, StringComparison.Ordinal))
        {
            return Rejected(
                existing.OperationId,
                "OperationIdReuse",
                "The operation ID has already been used with a different request.");
        }
    
        return new SyncResultDto(
            existing.OperationId,
            existing.Status,
            existing.ServerVersion,
            existing.ErrorCode,
            existing.ErrorMessage);
    }
    
    private static ProcessedSyncOperationRecord CreateProcessedRecord(
        SyncOperationDto operation,
        string userId,
        string payloadHash,
        SyncResultDto result)
    {
        return new ProcessedSyncOperationRecord(
            operation.OperationId,
            userId,
            payloadHash,
            result.Status,
            result.ServerVersion,
            result.ErrorCode,
            result.ErrorMessage,
            DateTimeOffset.UtcNow);
    }
    
    private async Task<SyncResultDto> PersistRejectedAsync(
        SyncOperationDto operation,
        string userId,
        string payloadHash,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existing = await processedOperations.GetByOperationIdAsync(
                    operation.OperationId,
                    ct);

                if (existing is not null)
                    return GetExistingResult(existing, userId, payloadHash);

                var result = Rejected(
                    operation.OperationId,
                    errorCode,
                    errorMessage);

                await processedOperations.AddAsync(
                    CreateProcessedRecord(
                        operation,
                        userId,
                        payloadHash,
                        result),
                    ct);

                return result;
            }, cancellationToken);
        }
        catch (DuplicateProcessedSyncOperationException)
        {
            var existing = await processedOperations.GetByOperationIdAsync(
                operation.OperationId,
                cancellationToken);

            if (existing is null)
                throw;

            return GetExistingResult(existing, userId, payloadHash);
        }
    }

    private static bool IsOwner(string? actual, string expected) =>
        string.Equals(actual?.Trim(), expected.Trim(), StringComparison.Ordinal);

    private static SyncResultDto Applied(Guid id, long version) =>
        new(id, SyncResultStatus.Applied, version, null, null);

    private static SyncResultDto Conflict(SyncOperationDto operation, long version) =>
        new(operation.OperationId, SyncResultStatus.Conflict, version,
            "VersionConflict", "The entity has changed on the server.");

    private static SyncResultDto Rejected(Guid id, string code, string message) =>
        new(id, SyncResultStatus.Rejected, null, code, message);

    private static SyncResultDto InvalidSnapshot(SyncOperationDto operation) =>
        Rejected(operation.OperationId, "InvalidSnapshot",
            "The snapshot does not match the entity type.");

    private static SyncResultDto InvalidCreate(SyncOperationDto operation) =>
        Rejected(operation.OperationId, "InvalidCreate",
            "Create requires BaseVersion 0 and a non-deleted snapshot.");

    private static SyncResultDto InvalidDeletion(SyncOperationDto operation) =>
        Rejected(operation.OperationId, "InvalidDeletion",
            "Delete and restore state do not match the operation.");

    private static SyncResultDto EntityNotFound(SyncOperationDto operation) =>
        Rejected(operation.OperationId, "EntityNotFound",
            "The entity does not exist.");

    private static SyncResultDto Forbidden(SyncOperationDto operation) =>
        Rejected(operation.OperationId, "Forbidden",
            "The user is not allowed to modify this entity.");
    
    
    private sealed class OperationRejectedException(
        string errorCode,
        string errorMessage,
        Exception innerException)
        : Exception(errorMessage, innerException)
    {
        public string ErrorCode { get; } = errorCode;
    }
    
    
    private static void WriteNoteSnapshot(
        BinaryWriter writer,
        NoteSnapshotDto? snapshot)
    {
        writer.Write(snapshot is not null);

        if (snapshot is null)
            return;

        WriteNullableString(writer, snapshot.Title);
        WriteNullableString(writer, snapshot.Content);
        WriteNullableGuid(writer, snapshot.TagId);

        writer.Write(snapshot.IsDeleted);

        WriteAudit(
            writer,
            snapshot.CreatedAt,
            snapshot.CreatedBy,
            snapshot.UpdatedAt,
            snapshot.UpdatedBy,
            snapshot.DeletedAt,
            snapshot.DeletedBy);
    }

    private static void WriteTagSnapshot(
        BinaryWriter writer,
        TagSnapshotDto? snapshot)
    {
        writer.Write(snapshot is not null);

        if (snapshot is null)
            return;

        WriteNullableString(writer, snapshot.Name);
        WriteNullableString(writer, snapshot.Color);

        writer.Write(snapshot.IsDeleted);

        WriteAudit(
            writer,
            snapshot.CreatedAt,
            snapshot.CreatedBy,
            snapshot.UpdatedAt,
            snapshot.UpdatedBy,
            snapshot.DeletedAt,
            snapshot.DeletedBy);
    }

    private static void WriteCommentSnapshot(
        BinaryWriter writer,
        CommentSnapshotDto? snapshot)
    {
        writer.Write(snapshot is not null);

        if (snapshot is null)
            return;

        WriteNullableString(writer, snapshot.Content);

        writer.Write(snapshot.NoteId.ToByteArray());

        WriteNullableString(writer, snapshot.AuthorId);

        writer.Write(snapshot.IsDeleted);

        WriteAudit(
            writer,
            snapshot.CreatedAt,
            snapshot.CreatedBy,
            snapshot.UpdatedAt,
            snapshot.UpdatedBy,
            snapshot.DeletedAt,
            snapshot.DeletedBy);
    }
    
    
    private static void WriteNullableString(
        BinaryWriter writer,
        string? value)
    {
        writer.Write(value is not null);

        if (value is not null)
            writer.Write(value);
    }

    private static void WriteNullableGuid(
        BinaryWriter writer,
        Guid? value)
    {
        writer.Write(value.HasValue);

        if (value.HasValue)
            writer.Write(value.Value.ToByteArray());
    }

    private static void WriteAudit(
        BinaryWriter writer,
        DateTimeOffset createdAt,
        string? createdBy,
        DateTimeOffset updatedAt,
        string? updatedBy,
        DateTimeOffset? deletedAt,
        string? deletedBy)
    {
        WriteDateTimeOffset(writer, createdAt);
        WriteNullableString(writer, createdBy);

        WriteDateTimeOffset(writer, updatedAt);
        WriteNullableString(writer, updatedBy);

        WriteNullableDateTimeOffset(writer, deletedAt);
        WriteNullableString(writer, deletedBy);
    }

    private static void WriteDateTimeOffset(
        BinaryWriter writer,
        DateTimeOffset value)
    {
        writer.Write(value.UtcDateTime.Ticks);
    }

    private static void WriteNullableDateTimeOffset(
        BinaryWriter writer,
        DateTimeOffset? value)
    {
        writer.Write(value.HasValue);

        if (value.HasValue)
            WriteDateTimeOffset(writer, value.Value);
    }
    
    private async Task<long?> GetCurrentServerVersionAsync(
        SyncOperationDto operation,
        CancellationToken cancellationToken)
    {
        return operation.EntityType switch
        {
            SyncEntityType.Note =>
                (await notes.GetByIdAsync(
                    operation.EntityId,
                    cancellationToken))?.SyncVersion.Value,

            SyncEntityType.Tag =>
                (await tags.GetByIdAsync(
                    operation.EntityId,
                    cancellationToken))?.SyncVersion.Value,

            SyncEntityType.Comment =>
                (await comments.GetByIdAsync(
                    operation.EntityId,
                    cancellationToken))?.SyncVersion.Value,

            _ => null
        };
    }
    
    private async Task<SyncResultDto> PersistConflictAsync(
        SyncOperationDto operation,
        string userId,
        string payloadHash,
        long serverVersion,
        CancellationToken cancellationToken)
    {
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var existing = await processedOperations.GetByOperationIdAsync(
                    operation.OperationId,
                    ct);

                if (existing is not null)
                    return GetExistingResult(existing, userId, payloadHash);

                var result = Conflict(operation, serverVersion);

                await processedOperations.AddAsync(
                    CreateProcessedRecord(
                        operation,
                        userId,
                        payloadHash,
                        result),
                    ct);

                return result;
            }, cancellationToken);
        }
        catch (DuplicateProcessedSyncOperationException)
        {
            var existing = await processedOperations.GetByOperationIdAsync(
                operation.OperationId,
                cancellationToken);

            if (existing is null)
                throw;

            return GetExistingResult(existing, userId, payloadHash);
        }
    }
}

import {
    NoteSnapshotDto,
    TagSnapshotDto,
    SyncOperationDto,
    SyncRequestDto,
    SyncSnapshotDto
} from '../web-api-client';

import { api, getCsrfToken } from '../api/api-client';
import { db, type PendingOperation } from '../db/database';

const APPLIED = 0;
const CONFLICT = 1;
const REJECTED = 2;

function toDate(value: string | undefined): Date | undefined {
    return value ? new Date(value) : undefined;
}

function toDto(operation: PendingOperation): SyncOperationDto {
    const snapshot = operation.snapshot;

    let syncSnapshot: SyncSnapshotDto;

    if (operation.entityType === 0 && snapshot.note) {
        const note = snapshot.note as {
            title: string;
            content: string;
            tagId?: string | null;
            isDeleted: boolean;
            createdAt: string;
            createdBy?: string | null;
            updatedAt: string;
            updatedBy?: string | null;
            deletedAt?: string | null;
            deletedBy?: string | null;
        };

        syncSnapshot = new SyncSnapshotDto({
            note: new NoteSnapshotDto({
                title: note.title,
                content: note.content,
                tagId: note.tagId ?? undefined,
                isDeleted: note.isDeleted,
                createdAt: new Date(note.createdAt),
                createdBy: note.createdBy ?? undefined,
                updatedAt: new Date(note.updatedAt),
                updatedBy: note.updatedBy ?? undefined,
                deletedAt: toDate(note.deletedAt ?? undefined),
                deletedBy: note.deletedBy ?? undefined
            }),
            tag: undefined,
            comment: undefined
        });
    } else if (operation.entityType === 1 && snapshot.tag) {
        const tag = snapshot.tag as {
            name: string;
            color?: string | null;
            isDeleted: boolean;
            createdAt: string;
            createdBy?: string | null;
            updatedAt: string;
            updatedBy?: string | null;
            deletedAt?: string | null;
            deletedBy?: string | null;
        };

        syncSnapshot = new SyncSnapshotDto({
            note: undefined,
            tag: new TagSnapshotDto({
                name: tag.name,
                color: tag.color ?? undefined,
                isDeleted: tag.isDeleted,
                createdAt: new Date(tag.createdAt),
                createdBy: tag.createdBy ?? undefined,
                updatedAt: new Date(tag.updatedAt),
                updatedBy: tag.updatedBy ?? undefined,
                deletedAt: toDate(tag.deletedAt ?? undefined),
                deletedBy: tag.deletedBy ?? undefined
            }),
            comment: undefined
        });
    } else {
        throw new Error(`Некорректный снимок операции ${operation.operationId}.`);
    }

    return new SyncOperationDto({
        operationId: operation.operationId,
        entityId: operation.entityId,
        entityType: operation.entityType,
        operationType: operation.operationType,
        baseVersion: operation.baseVersion,
        snapshot: syncSnapshot
    });
}


async function applyResult(
    operation: PendingOperation,
    result: { status: number; serverVersion?: number; errorCode?: string; errorMessage?: string }
) {
    await db.transaction('rw', db.notes, db.tags, db.operations, async () => {
        if (result.status === APPLIED) {
            if (result.serverVersion === undefined) {
                throw new Error('Сервер не вернул новую версию сущности.');
            }

            const current = await db.operations.get(operation.operationId);

            if (current && JSON.stringify(current.snapshot) !== JSON.stringify(operation.snapshot)) {
                await db.operations.delete(operation.operationId);

                await db.operations.add({
                    ...current,
                    operationId: crypto.randomUUID(),
                    operationType: current.operationType === 0 ? 1 : current.operationType,
                    baseVersion: result.serverVersion,
                    createdAt: new Date().toISOString(),
                    attempts: 0,
                    lastAttemptAt: undefined,
                    lastStatus: undefined,
                    lastError: undefined
                });

                if (operation.entityType === 0) {
                    await db.notes.update(operation.entityId, {
                        syncVersion: result.serverVersion,
                        isDirty: true
                    });
                } else if (operation.entityType === 1) {
                    await db.tags.update(operation.entityId, {
                        syncVersion: result.serverVersion,
                        isDirty: true
                    });
                }

                return;
            }

            if (operation.entityType === 0) {
                await db.notes.update(operation.entityId, {
                    syncVersion: result.serverVersion,
                    isDirty: false
                });
            } else if (operation.entityType === 1) {
                await db.tags.update(operation.entityId, {
                    syncVersion: result.serverVersion,
                    isDirty: false
                });
            }

            await db.operations.delete(operation.operationId);
            return;
        }

        await db.operations.update(operation.operationId, {
            lastAttemptAt: new Date().toISOString(),
            lastStatus: result.status,
            lastError: result.errorMessage ?? result.errorCode ?? 'Ошибка синхронизации',
            attempts: operation.attempts + 1
        });
    });
}

export const syncService = {
    async synchronize(): Promise<void> {
        const operations = await db.operations
            .orderBy('createdAt')
            .limit(100)
            .toArray();

        if (operations.length === 0) return;

        const request = new SyncRequestDto({
            operations: operations.map(toDto)
        });

        const response = await api.sync.process(getCsrfToken(), request);

        for (const operation of operations) {
            const result = response.results.find(
                item => item.operationId === operation.operationId
            );

            if (!result) {
                continue;
            }

            await applyResult(operation, result);
        }
    }
};
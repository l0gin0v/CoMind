import Dexie, { type EntityTable } from 'dexie';

export interface LocalNote {
    id: string;
    title: string;
    content: string;
    tagId?: string;
    syncVersion: number;
    createdAt: string;
    createdBy?: string;
    updatedAt: string;
    updatedBy?: string;
    deletedAt?: string;
    deletedBy?: string;
    isDeleted: boolean;
    isDirty: boolean;
}

export interface LocalTag {
    id: string;
    name: string;
    color?: string;
    syncVersion: number;
    createdAt: string;
    createdBy?: string;
    updatedAt: string;
    updatedBy?: string;
    deletedAt?: string;
    deletedBy?: string;
    isDeleted: boolean;
    isDirty: boolean;
}

export interface PendingOperation {
    operationId: string;
    entityId: string;
    entityType: number;
    operationType: number;
    baseVersion: number;
    snapshot: {
        note?: unknown;
        tag?: unknown;
        comment?: unknown;
    };
    createdAt: string;
    attempts: number;
    lastAttemptAt?: string;
    lastStatus?: number;
    lastError?: string;
}

class CoMindDatabase extends Dexie {
    notes!: EntityTable<LocalNote, 'id'>;
    tags!: EntityTable<LocalTag, 'id'>;
    operations!: EntityTable<PendingOperation, 'operationId'>;

    constructor() {
        super('CoMindDatabase');

        this.version(1).stores({
            notes: 'id, tagId, isDeleted, isDirty',
            tags: 'id, name, isDeleted, isDirty',
            operations: 'operationId, entityId, entityType, createdAt'
        });
    }
}

export const db = new CoMindDatabase();
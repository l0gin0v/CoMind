import { db, type LocalNote, type LocalTag, type PendingOperation } from './database';

const CREATE = 0;
const UPDATE = 1;
const DELETE = 2;

const NOTE = 0;
const TAG = 1;

function createOperation(
    entityId: string,
    entityType: number,
    operationType: number,
    baseVersion: number,
    snapshot: PendingOperation['snapshot']
): PendingOperation {
    return {
        operationId: crypto.randomUUID(),
        entityId,
        entityType,
        operationType,
        baseVersion,
        snapshot,
        createdAt: new Date().toISOString(),
        attempts: 0
    };
}

function noteSnapshot(note: LocalNote) {
    return {
        note: {
            title: note.title,
            content: note.content,
            tagId: note.tagId ?? null,
            isDeleted: note.isDeleted,
            createdAt: note.createdAt,
            createdBy: note.createdBy ?? null,
            updatedAt: note.updatedAt,
            updatedBy: note.updatedBy ?? null,
            deletedAt: note.deletedAt ?? null,
            deletedBy: note.deletedBy ?? null
        }
    };
}

function tagSnapshot(tag: LocalTag) {
    return {
        tag: {
            name: tag.name,
            color: tag.color ?? null,
            isDeleted: tag.isDeleted,
            createdAt: tag.createdAt,
            createdBy: tag.createdBy ?? null,
            updatedAt: tag.updatedAt,
            updatedBy: tag.updatedBy ?? null,
            deletedAt: tag.deletedAt ?? null,
            deletedBy: tag.deletedBy ?? null
        }
    };
}

async function enqueue(
    entityId: string,
    entityType: number,
    operationType: number,
    baseVersion: number,
    snapshot: PendingOperation['snapshot']
) {
    const existing = await db.operations
        .where('entityId')
        .equals(entityId)
        .filter(operation => operation.entityType === entityType)
        .first();

    if (existing) {
        existing.snapshot = snapshot;

        if (existing.operationType !== CREATE) {
            existing.operationType = operationType;
        }

        await db.operations.put(existing);
        return;
    }

    await db.operations.add(
        createOperation(entityId, entityType, operationType, baseVersion, snapshot)
    );
}

export const localRepository = {
    async getNotes() {
        return db.notes.toArray();
    },

    async getTags() {
        return db.tags.toArray();
    },

    async createNote(title: string, content: string, tagId?: string) {
        const now = new Date().toISOString();

        const note: LocalNote = {
            id: crypto.randomUUID(),
            title,
            content,
            tagId,
            syncVersion: 0,
            createdAt: now,
            updatedAt: now,
            isDeleted: false,
            isDirty: true
        };

        await db.transaction('rw', db.notes, db.operations, async () => {
            await db.notes.add(note);
            await enqueue(note.id, NOTE, CREATE, 0, noteSnapshot(note));
        });

        return note;
    },

    async updateNote(id: string, changes: Partial<Pick<LocalNote, 'title' | 'content' | 'tagId'>>) {
        await db.transaction('rw', db.notes, db.operations, async () => {
            const note = await db.notes.get(id);
            if (!note || note.isDeleted) throw new Error('Заметка не найдена.');

            Object.assign(note, changes, {
                updatedAt: new Date().toISOString(),
                isDirty: true
            });

            await db.notes.put(note);
            await enqueue(id, NOTE, UPDATE, note.syncVersion, noteSnapshot(note));
        });
    },

    async archiveNote(id: string) {
        await db.transaction('rw', db.notes, db.operations, async () => {
            const note = await db.notes.get(id);
            if (!note || note.isDeleted) throw new Error('Заметка не найдена.');

            note.isDeleted = true;
            note.deletedAt = new Date().toISOString();
            note.updatedAt = note.deletedAt;
            note.isDirty = true;

            await db.notes.put(note);
            await enqueue(id, NOTE, DELETE, note.syncVersion, noteSnapshot(note));
        });
    },

    async restoreNote(id: string) {
        await db.transaction('rw', db.notes, db.operations, async () => {
            const note = await db.notes.get(id);
            if (!note || !note.isDeleted) throw new Error('Заметка не найдена.');

            note.isDeleted = false;
            note.deletedAt = undefined;
            note.deletedBy = undefined;
            note.updatedAt = new Date().toISOString();
            note.isDirty = true;

            await db.notes.put(note);
            await enqueue(id, NOTE, UPDATE, note.syncVersion, noteSnapshot(note));
        });
    },

    async createTag(name: string, color?: string) {
        const now = new Date().toISOString();

        const tag: LocalTag = {
            id: crypto.randomUUID(),
            name,
            color,
            syncVersion: 0,
            createdAt: now,
            updatedAt: now,
            isDeleted: false,
            isDirty: true
        };

        await db.transaction('rw', db.tags, db.operations, async () => {
            await db.tags.add(tag);
            await enqueue(tag.id, TAG, CREATE, 0, tagSnapshot(tag));
        });

        return tag;
    },

    async updateTag(id: string, name: string, color?: string) {
        await db.transaction('rw', db.tags, db.operations, async () => {
            const tag = await db.tags.get(id);
            if (!tag || tag.isDeleted) throw new Error('Тег не найден.');

            tag.name = name;
            tag.color = color;
            tag.updatedAt = new Date().toISOString();
            tag.isDirty = true;

            await db.tags.put(tag);
            await enqueue(id, TAG, UPDATE, tag.syncVersion, tagSnapshot(tag));
        });
    },

    async archiveTag(id: string) {
        await db.transaction('rw', db.tags, db.operations, async () => {
            const tag = await db.tags.get(id);
            if (!tag || tag.isDeleted) throw new Error('Тег не найден.');

            tag.isDeleted = true;
            tag.deletedAt = new Date().toISOString();
            tag.updatedAt = tag.deletedAt;
            tag.isDirty = true;

            await db.tags.put(tag);
            await enqueue(id, TAG, DELETE, tag.syncVersion, tagSnapshot(tag));
        });
    },

    async restoreTag(id: string) {
        await db.transaction('rw', db.tags, db.operations, async () => {
            const tag = await db.tags.get(id);
            if (!tag || !tag.isDeleted) throw new Error('Тег не найден.');

            tag.isDeleted = false;
            tag.deletedAt = undefined;
            tag.deletedBy = undefined;
            tag.updatedAt = new Date().toISOString();
            tag.isDirty = true;

            await db.tags.put(tag);
            await enqueue(id, TAG, UPDATE, tag.syncVersion, tagSnapshot(tag));
        });
    }
};
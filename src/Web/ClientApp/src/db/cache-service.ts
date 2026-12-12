import { api } from '../api/api-client';
import { db, type LocalNote, type LocalTag } from './database';

export const cacheService = {
    async refresh(): Promise<void> {
        const [notes, archivedNotes, tags, archivedTags] = await Promise.all([
            api.notes.getNotes(),
            api.notes.getArchivedNotes(),
            api.tags.getTags(),
            api.tags.getArchivedTags()
        ]);

        await db.transaction('rw', db.notes, db.tags, async () => {
            for (const item of [...notes, ...archivedNotes]) {
                const local = await db.notes.get(item.id);
                if (local?.isDirty) continue;

                const note: LocalNote = {
                    id: item.id,
                    title: item.title,
                    content: item.content,
                    tagId: item.tagId,
                    syncVersion: item.syncVersion,
                    createdAt: item.createdAt.toISOString(),
                    createdBy: item.createdBy,
                    updatedAt: item.updatedAt.toISOString(),
                    updatedBy: item.updatedBy,
                    deletedAt: item.deletedAt?.toISOString(),
                    deletedBy: item.deletedBy,
                    isDeleted: !!item.deletedAt,
                    isDirty: false
                };

                await db.notes.put(note);
            }

            for (const item of [...tags, ...archivedTags]) {
                const local = await db.tags.get(item.id);
                if (local?.isDirty) continue;

                const tag: LocalTag = {
                    id: item.id,
                    name: item.name,
                    color: item.color,
                    syncVersion: item.syncVersion,
                    createdAt: item.createdAt.toISOString(),
                    createdBy: item.createdBy,
                    updatedAt: item.updatedAt.toISOString(),
                    updatedBy: item.updatedBy,
                    deletedAt: item.deletedAt?.toISOString(),
                    deletedBy: item.deletedBy,
                    isDeleted: !!item.deletedAt,
                    isDirty: false
                };

                await db.tags.put(tag);
            }
        });
    }
};
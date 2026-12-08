import { useCallback, useEffect, useState } from 'react';
import {
    NotesClient,
    CreateNoteCommand,
    UpdateNoteCommand,
} from '../../web-api-client';
import { NotesSidebar } from './NotesSidebar';
import { NoteEditor } from './NoteEditor';
import {
    TagsClient,
    CreateTagCommand,
    UpdateTagCommand,
} from '../../web-api-client';
import { TagsSidebar } from '../tags/TagsSidebar';

const client = new NotesClient();
const tagsClient = new TagsClient();

export function NotesWorkspace() {
    const [notes, setNotes] = useState([]);
    const [archivedNotes, setArchivedNotes] = useState([]);
    const [selectedNoteId, setSelectedNoteId] = useState(null);
    const [tags, setTags] = useState([]);
    const [archivedTags, setArchivedTags] = useState([]);
    const [mode, setMode] = useState('active');
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState('');

    const loadNotes = useCallback(async () => {
        setIsLoading(true);
        setError('');

        try {
            const result = await client.getNotes();
            setNotes(result);
            setSelectedNoteId(currentId =>
                result.some(note => note.id === currentId)
                    ? currentId
                    : result[0]?.id ?? null
            );
        } catch {
            setError('Не удалось загрузить заметки.');
        } finally {
            setIsLoading(false);
        }
    }, []);

    const loadArchivedNotes = useCallback(async () => {
        setIsLoading(true);
        setError('');

        try {
            const result = await client.getArchivedNotes();
            setArchivedNotes(result);
            setSelectedNoteId(currentId =>
                result.some(note => note.id === currentId)
                    ? currentId
                    : result[0]?.id ?? null
            );
        } catch {
            setError('Не удалось загрузить архив.');
        } finally {
            setIsLoading(false);
        }
    }, []);

    const loadTags = useCallback(async () => {
        try {
            const result = await tagsClient.getTags();
            setTags(result);
        } catch {
            setError('Не удалось загрузить теги.');
        }
    }, []);

    const loadArchivedTags = useCallback(async () => {
        const result = await tagsClient.getArchivedTags();
        setArchivedTags(result);
    }, []);

    useEffect(() => {
        loadNotes();
        loadTags();
    }, [loadNotes, loadTags]);

    const switchMode = async (nextMode) => {
        if (nextMode === mode) return;

        setMode(nextMode);
        setSelectedNoteId(null);

        if (nextMode === 'archive') {
            await loadArchivedNotes();
        } else {
            await loadNotes();
        }
    };

    const createNote = async () => {
        setError('');

        try {
            const id = await client.createNote(
                new CreateNoteCommand({
                    title: 'Новая заметка',
                    content: '',
                })
            );

            await loadNotes();
            setSelectedNoteId(id);
        } catch {
            setError('Не удалось создать заметку.');
        }
    };

    const updateNote = async (updatedNote) => {
        setError('');

        try {
            await client.updateNote(
                updatedNote.id,
                new UpdateNoteCommand({
                    noteId: updatedNote.id,
                    title: updatedNote.title,
                    content: updatedNote.content,
                    tagId: updatedNote.tagId || undefined,
                })
            );

            setNotes(current =>
                current.map(note =>
                    note.id === updatedNote.id ? updatedNote : note
                )
            );
        } catch {
            setError('Не удалось сохранить заметку.');
            await loadNotes();
        }
    };

    const archiveNote = async () => {
        if (!selectedNote) return;

        setError('');

        try {
            await client.deleteNote(selectedNote.id);

            const remaining = notes.filter(
                note => note.id !== selectedNote.id
            );

            setNotes(remaining);
            setSelectedNoteId(remaining[0]?.id ?? null);
        } catch {
            setError('Не удалось переместить заметку в архив.');
        }
    };

    const restoreNote = async () => {
        if (!selectedNote) return;

        setError('');

        try {
            await client.restoreNote(selectedNote.id);

            setArchivedNotes(current =>
                current.filter(note => note.id !== selectedNote.id)
            );

            setNotes(current => [...current, selectedNote]);
            setMode('active');
            setSelectedNoteId(selectedNote.id);
        } catch {
            setError('Не удалось восстановить заметку.');
        }
    };

    const createTag = async (name, color) => {
        await tagsClient.createTag(
            new CreateTagCommand({
                name,
                color,
            })
        );

        await loadTags();
    };

    const updateTag = async (tagId, name, color) => {
        await tagsClient.updateTag(
            tagId,
            new UpdateTagCommand({
                tagId,
                name,
                color,
            })
        );

        await loadTags();
    };

    const archiveTag = async (tagId) => {
        await tagsClient.deleteTag(tagId);
        await loadTags();
    };

    const restoreTag = async (tagId) => {
        await tagsClient.restoreTag(tagId);
        await Promise.all([loadTags(), loadArchivedTags()]);
    };

    const currentNotes = mode === 'active' ? notes : archivedNotes;

    const selectedNote = currentNotes.find(
        note => note.id === selectedNoteId
    );

    if (isLoading) {
        return <p>Загрузка заметок...</p>;
    }

    return (
        <section className="notes-workspace">
            <TagsSidebar
                tags={tags}
                archivedTags={archivedTags}
                onCreate={createTag}
                onUpdate={updateTag}
                onArchive={archiveTag}
                onRestore={restoreTag}
                onLoadArchived={loadArchivedTags}
            />
            <div className="notes-sidebar">
                <div className="notes-sidebar-header">
                    <h2>{mode === 'active' ? 'Мои заметки' : 'Архив'}</h2>

                    {mode === 'active' && (
                        <button
                            type="button"
                            className="icon-btn"
                            onClick={createNote}
                            aria-label="Создать заметку"
                            title="Создать заметку"
                        >
                            +
                        </button>
                    )}
                </div>

                <div className="notes-mode-switch">
                    <button
                        type="button"
                        className={mode === 'active' ? 'active' : ''}
                        onClick={() => switchMode('active')}
                    >
                        Заметки
                    </button>

                    <button
                        type="button"
                        className={mode === 'archive' ? 'active' : ''}
                        onClick={() => switchMode('archive')}
                    >
                        Архив
                    </button>
                </div>

                <ul className="notes-list">
                    {currentNotes.map(note => (
                        <li key={note.id}>
                            <button
                                type="button"
                                className="notes-list-item"
                                aria-current={
                                    selectedNoteId === note.id ? 'true' : undefined
                                }
                                onClick={() => setSelectedNoteId(note.id)}
                            >
                                <span>{note.title || 'Без названия'}</span>
                            </button>
                        </li>
                    ))}
                </ul>
            </div>

            {error && (
                <p className="error" role="alert">
                    {error}
                    {' '}
                    <button
                        type="button"
                        onClick={mode === 'active' ? loadNotes : loadArchivedNotes}
                    >
                        Повторить
                    </button>
                </p>
            )}

            {mode === 'active' ? (
                <NoteEditor
                    note={selectedNote}
                    tags={tags}
                    onSave={updateNote}
                    onArchive={archiveNote}
                />
            ) : (
                <section className="notes-editor">
                    {selectedNote ? (
                        <>
                            <h2>{selectedNote.title}</h2>
                            <pre className="notes-archived-content">
                                {selectedNote.content}
                            </pre>

                            <div className="notes-editor-actions">
                                <button
                                    type="button"
                                    onClick={restoreNote}
                                >
                                    Восстановить
                                </button>
                            </div>
                        </>
                    ) : (
                        <p>Выберите заметку из архива.</p>
                    )}
                </section>
            )}
        </section>
    );
}
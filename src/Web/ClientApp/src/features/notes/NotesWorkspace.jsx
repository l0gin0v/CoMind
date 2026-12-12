import { useCallback, useEffect, useState } from 'react';
import { NoteEditor } from './NoteEditor';
import { TagsSidebar } from '../tags/TagsSidebar';
import { localRepository } from '../../db/local-repository';
import { cacheService } from '../../db/cache-service';
import { syncService } from '../../sync/sync-service';

export function NotesWorkspace() {
    const [notes, setNotes] = useState([]);
    const [archivedNotes, setArchivedNotes] = useState([]);
    const [selectedNoteId, setSelectedNoteId] = useState(null);
    const [tags, setTags] = useState([]);
    const [archivedTags, setArchivedTags] = useState([]);
    const [mode, setMode] = useState('active');
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState('');
    const [isOnline, setIsOnline] = useState(navigator.onLine);

    const loadNotes = useCallback(async () => {
        const allNotes = await localRepository.getNotes();
        const active = allNotes.filter(note => !note.isDeleted);

        setNotes(active);
        setSelectedNoteId(current =>
            active.some(note => note.id === current)
                ? current
                : active[0]?.id ?? null
        );
    }, []);

    const loadArchivedNotes = useCallback(async () => {
        const allNotes = await localRepository.getNotes();
        setArchivedNotes(allNotes.filter(note => note.isDeleted));
    }, []);

    const loadTags = useCallback(async () => {
        const allTags = await localRepository.getTags();
        setTags(allTags.filter(tag => !tag.isDeleted));
    }, []);

    const loadArchivedTags = useCallback(async () => {
        const allTags = await localRepository.getTags();
        setArchivedTags(allTags.filter(tag => tag.isDeleted));
    }, []);

    useEffect(() => {
        const initialize = async () => {
            try {
                if (navigator.onLine) {
                    await cacheService.refresh();
                    await syncService.synchronize();
                }

                await Promise.all([
                    loadNotes(),
                    loadArchivedNotes(),
                    loadTags(),
                    loadArchivedTags()
                ]);
            } catch (error) {
                setError(error.message);
            } finally {
                setIsLoading(false);
            }
        };

        initialize();
    }, [
        loadNotes,
        loadArchivedNotes,
        loadTags,
        loadArchivedTags
    ]);

    useEffect(() => {
        let serverAvailable = true;
        let isChecking = false;

        const checkConnection = async () => {
            if (isChecking) return;

            isChecking = true;

            try {
                const response = await fetch('/api/Users/antiforgery-token', {
                    method: 'GET',
                    cache: 'no-store',
                    credentials: 'same-origin'
                });

                if (!response.ok) {
                    serverAvailable = false;
                    setIsOnline(false);
                    return;
                }

                setIsOnline(true);

                if (!serverAvailable) {
                    try {
                        await syncService.synchronize();
                        await cacheService.refresh();

                        await Promise.all([
                            loadNotes(),
                            loadArchivedNotes(),
                            loadTags(),
                            loadArchivedTags()
                        ]);

                        serverAvailable = true;
                    } catch {
                        serverAvailable = false;
                    }
                }
            } catch {
                serverAvailable = false;
                setIsOnline(false);
            } finally {
                isChecking = false;
            }
        };

        const intervalId = window.setInterval(checkConnection, 5000);

        checkConnection();

        return () => window.clearInterval(intervalId);
    }, [
        loadNotes,
        loadArchivedNotes,
        loadTags,
        loadArchivedTags
    ]);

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
        try {
            const note = await localRepository.createNote('Новая заметка', '');
            await loadNotes();
            setSelectedNoteId(note.id);
        } catch (error) {
            setError(error.message);
        }
    };

    const updateNote = async (id, title, content, tagId) => {
        try {
            await localRepository.updateNote(id, { title, content, tagId });
            await loadNotes();
        } catch (error) {
            setError(error.message);
        }
    };

    const archiveNote = async (id) => {
        try {
            await localRepository.archiveNote(id);
            await loadNotes();
            await loadArchivedNotes();
        } catch (error) {
            setError(error.message);
        }
    };

    const restoreNote = async (id) => {
        try {
            await localRepository.restoreNote(id);
            await loadNotes();
            await loadArchivedNotes();
        } catch (error) {
            setError(error.message);
        }
    };

    const createTag = async (name, color) => {
        try {
            await localRepository.createTag(name, color);
            await loadTags();
        } catch (error) {
            setError(error.message);
        }
    };

    const updateTag = async (id, name, color) => {
        try {
            await localRepository.updateTag(id, name, color);
            await loadTags();
        } catch (error) {
            setError(error.message);
        }
    };

    const archiveTag = async (id) => {
        try {
            await localRepository.archiveTag(id);
            await loadTags();
            await loadArchivedTags();
        } catch (error) {
            setError(error.message);
        }
    };

    const restoreTag = async (id) => {
        try {
            await localRepository.restoreTag(id);
            await loadTags();
            await loadArchivedTags();
        } catch (error) {
            setError(error.message);
        }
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
            <div className={`connection-status ${isOnline ? 'online' : 'offline'}`}>
                {isOnline ? 'В сети' : 'Не в сети'}
            </div>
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

                {error && (
                    <p className="error" role="alert">
                        {error}{' '}
                        <button
                            type="button"
                            onClick={mode === 'active' ? loadNotes : loadArchivedNotes}
                        >
                            Повторить
                        </button>
                    </p>
                )}
            </div>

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
                                    onClick={() => restoreNote(selectedNote.id)}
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
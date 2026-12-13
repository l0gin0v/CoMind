import { Plus } from 'lucide-react';

export function NotesSidebar({
                                 notes,
                                 selectedNoteId,
                                 onSelect,
                                 onCreate,
                                 isCreating,
                             }) {
    return (
        <aside className="notes-sidebar">
            <header className="notes-sidebar-header">
                <h2>Мои заметки</h2>

                <button
                    type="button"
                    className="icon-btn"
                    onClick={onCreate}
                    disabled={isCreating}
                    aria-label="Создать заметку"
                    title="Создать заметку"
                >
                    <Plus size={20} />
                </button>
            </header>

            <ul className="notes-list">
                {notes.map(note => (
                    <li key={note.id}>
                        <button
                            type="button"
                            className="notes-list-item"
                            aria-current={
                                selectedNoteId === note.id
                                    ? 'true'
                                    : undefined
                            }
                            onClick={() => onSelect(note.id)}
                        >
                            <span>{note.title || 'Без названия'}</span>
                        </button>
                    </li>
                ))}
            </ul>
        </aside>
    );
}

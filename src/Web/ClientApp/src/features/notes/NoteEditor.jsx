
import { useEffect, useState } from 'react';

export function NoteEditor({
                               note,
                               tags = [],
                               onSave,
                               onArchive,
                               isSaving,
                           }) {
    const [title, setTitle] = useState(note?.title ?? '');
    const [content, setContent] = useState(note?.content ?? '');
    const [tagId, setTagId] = useState(note?.tagId ?? '');

    useEffect(() => {
        setTitle(note?.title ?? '');
        setContent(note?.content ?? '');
        setTagId(note?.tagId ?? '');
    }, [note?.id, note?.title, note?.content, note?.tagId]);

    if (!note) {
        return (
            <section className="notes-editor notes-empty">
                <p>Выберите заметку или создайте новую.</p>
            </section>
        );
    }

    const hasChanges =
        title !== note.title ||
        content !== note.content ||
        (tagId || null) !== (note.tagId || null);

    const handleSave = () => {
        onSave({
            id: note.id,
            title,
            content,
            tagId: tagId || null,
        });
    };

    return (
        <section className="notes-editor">
            <input
                className="notes-title-input"
                type="text"
                maxLength={200}
                value={title}
                onChange={event => setTitle(event.target.value)}
                placeholder="Название заметки"
                aria-label="Название заметки"
                required
            />

            <label>
                Тег
                <select
                    value={tagId}
                    onChange={event => setTagId(event.target.value)}
                    aria-label="Тег заметки"
                >
                    <option value="">Без тега</option>

                    {tags.map(tag => (
                        <option key={tag.id} value={tag.id}>
                            {tag.name}
                        </option>
                    ))}
                </select>
            </label>

            <textarea
                className="notes-content-input"
                value={content}
                onChange={event => setContent(event.target.value)}
                placeholder="Начните писать... Поддерживается Markdown."
                aria-label="Содержимое заметки"
            />

            <div className="notes-editor-actions">
                <button
                    type="button"
                    onClick={handleSave}
                    disabled={!hasChanges || isSaving || !title.trim()}
                >
                    {isSaving ? 'Сохранение...' : 'Сохранить'}
                </button>

                <button
                    type="button"
                    className="secondary"
                    onClick={onArchive}
                    disabled={isSaving}
                >
                    В архив
                </button>
            </div>
        </section>
    );
}
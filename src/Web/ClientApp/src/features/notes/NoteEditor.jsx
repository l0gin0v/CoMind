import { useEffect, useState } from 'react';

export function NoteEditor({
                               note,
                               tags = [],
                               onSave,
                               onArchive,
                           }) {
    const [title, setTitle] = useState(note?.title ?? '');
    const [content, setContent] = useState(note?.content ?? '');
    const [tagId, setTagId] = useState(note?.tagId ?? '');
    const [isSaving, setIsSaving] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        setTitle(note?.title ?? '');
        setContent(note?.content ?? '');
        setTagId(note?.tagId ?? '');
        setError('');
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

    const handleSave = async () => {
        if (!hasChanges || !title.trim() || isSaving) return;

        setIsSaving(true);
        setError('');

        try {
            await onSave({
                id: note.id,
                title,
                content,
                tagId: tagId || null,
            });
        } catch {
            setError('Не удалось сохранить заметку.');
        } finally {
            setIsSaving(false);
        }
    };

    const handleArchive = async () => {
        if (isSaving) return;

        setIsSaving(true);
        setError('');

        try {
            await onArchive();
        } catch {
            setError('Не удалось переместить заметку в архив.');
        } finally {
            setIsSaving(false);
        }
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

            {error && (
                <p className="error" role="alert">
                    {error}
                </p>
            )}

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
                    onClick={handleArchive}
                    disabled={isSaving}
                >
                    В архив
                </button>
            </div>
        </section>
    );
}

import { useState } from 'react';
import { Plus, Pencil, Archive, RotateCcw, Check, X } from 'lucide-react';

const supportedColors = [
    '#E05C4D',
    '#D98B2B',
    '#4CAF50',
    '#26A69A',
    '#5C6BC0',
    '#AB47BC',
    '#78909C',
];

export function TagsSidebar({
                                tags,
                                archivedTags,
                                onCreate,
                                onUpdate,
                                onArchive,
                                onRestore,
                                onLoadArchived,
                            }) {
    const [isCreating, setIsCreating] = useState(false);
    const [name, setName] = useState('');
    const [color, setColor] = useState(supportedColors[0]);
    const [editingTagId, setEditingTagId] = useState(null);
    const [editingName, setEditingName] = useState('');
    const [editingColor, setEditingColor] = useState(supportedColors[0]);
    const [showArchived, setShowArchived] = useState(false);
    const [error, setError] = useState('');

    const handleCreate = async (event) => {
        event.preventDefault();

        if (!name.trim()) {
            setError('Введите название тега.');
            return;
        }

        try {
            setError('');
            await onCreate(name.trim(), color);
            setName('');
            setIsCreating(false);
        } catch {
            setError('Не удалось создать тег.');
        }
    };

    const startEditing = (tag) => {
        setEditingTagId(tag.id);
        setEditingName(tag.name);
        setEditingColor(tag.color || supportedColors[0]);
        setError('');
    };

    const handleUpdate = async (event) => {
        event.preventDefault();

        if (!editingName.trim()) {
            setError('Введите название тега.');
            return;
        }

        const originalTag = tags.find(tag => tag.id === editingTagId);

        if (
            originalTag &&
            originalTag.name === editingName.trim() &&
            (originalTag.color || supportedColors[0]) === editingColor
        ) {
            setEditingTagId(null);
            return;
        }

        try {
            setError('');
            await onUpdate(editingTagId, editingName.trim(), editingColor);
            setEditingTagId(null);
        } catch {
            setError('Не удалось изменить тег.');
        }
    };

    const handleArchive = async (tagId) => {
        try {
            setError('');
            await onArchive(tagId);
        } catch {
            setError('Не удалось архивировать тег. Возможно, он назначен заметке.');
        }
    };

    const handleRestore = async (tagId) => {
        try {
            setError('');
            await onRestore(tagId);
        } catch {
            setError('Не удалось восстановить тег.');
        }
    };

    const toggleArchived = async () => {
        const nextValue = !showArchived;
        setShowArchived(nextValue);

        if (nextValue) {
            try {
                setError('');
                await onLoadArchived();
            } catch {
                setError('Не удалось загрузить архив тегов.');
            }
        }
    };

    return (
        <aside className="tags-sidebar">
            <div className="tags-sidebar-header">
                <h3>Теги</h3>

                {!showArchived && (
                    <button
                        type="button"
                        className="icon-btn"
                        onClick={() => setIsCreating(value => !value)}
                        aria-label="Создать тег"
                        title="Создать тег"
                    >
                        <Plus size={18} />
                    </button>
                )}
            </div>

            {!showArchived && isCreating && (
                <form className="tag-create-form" onSubmit={handleCreate}>
                    <input
                        type="text"
                        value={name}
                        onChange={event => setName(event.target.value)}
                        placeholder="Название тега"
                        maxLength={50}
                        aria-label="Название тега"
                        autoFocus
                    />

                    <label>
                        Цвет
                        <select
                            value={color}
                            onChange={event => setColor(event.target.value)}
                        >
                            {supportedColors.map(value => (
                                <option key={value} value={value}>{value}</option>
                            ))}
                        </select>
                    </label>

                    <div className="tag-form-actions">
                        <button type="submit">Создать</button>
                        <button
                            type="button"
                            className="secondary"
                            onClick={() => setIsCreating(false)}
                        >
                            Отмена
                        </button>
                    </div>
                </form>
            )}

            <button
                type="button"
                className="tags-archive-toggle"
                onClick={toggleArchived}
            >
                {showArchived ? '← Активные теги' : 'Архив тегов'}
            </button>

            {error && <p className="error" role="alert">{error}</p>}

            {!showArchived ? (
                <ul className="tags-list">
                    {tags.map(tag => (
                        <li key={tag.id} className="tag-list-item">
                            {editingTagId === tag.id ? (
                                <form onSubmit={handleUpdate} className="tag-edit-form">
                                    <input
                                        value={editingName}
                                        onChange={event => setEditingName(event.target.value)}
                                        maxLength={50}
                                        aria-label="Название тега"
                                        autoFocus
                                    />

                                    <select
                                        value={editingColor}
                                        onChange={event => setEditingColor(event.target.value)}
                                        aria-label="Цвет тега"
                                    >
                                        {supportedColors.map(value => (
                                            <option key={value} value={value}>{value}</option>
                                        ))}
                                    </select>

                                    <button type="submit" aria-label="Сохранить">
                                        <Check size={16} />
                                    </button>
                                    <button
                                        type="button"
                                        aria-label="Отменить"
                                        onClick={() => setEditingTagId(null)}
                                    >
                                        <X size={16} />
                                    </button>
                                </form>
                            ) : (
                                <>
                                    <span
                                        className="tag-color"
                                        style={{ backgroundColor: tag.color || '#78909C' }}
                                    />
                                    <span className="tag-name">{tag.name}</span>

                                    <button
                                        type="button"
                                        className="tag-action"
                                        onClick={() => startEditing(tag)}
                                        aria-label={`Изменить тег ${tag.name}`}
                                        title="Изменить"
                                    >
                                        <Pencil size={15} />
                                    </button>

                                    <button
                                        type="button"
                                        className="tag-action"
                                        onClick={() => handleArchive(tag.id)}
                                        aria-label={`Архивировать тег ${tag.name}`}
                                        title="Архивировать"
                                    >
                                        <Archive size={15} />
                                    </button>
                                </>
                            )}
                        </li>
                    ))}
                </ul>
            ) : (
                <ul className="tags-list">
                    {archivedTags.map(tag => (
                        <li key={tag.id} className="tag-list-item">
                            <span
                                className="tag-color"
                                style={{ backgroundColor: tag.color || '#78909C' }}
                            />
                            <span className="tag-name">{tag.name}</span>

                            <button
                                type="button"
                                className="tag-action"
                                onClick={() => handleRestore(tag.id)}
                                aria-label={`Восстановить тег ${tag.name}`}
                                title="Восстановить"
                            >
                                <RotateCcw size={15} />
                            </button>
                        </li>
                    ))}
                </ul>
            )}

            {((showArchived && archivedTags.length === 0) ||
                (!showArchived && tags.length === 0)) && (
                <p className="tags-empty">
                    {showArchived ? 'Архив тегов пуст.' : 'Пока нет тегов.'}
                </p>
            )}
        </aside>
    );
}
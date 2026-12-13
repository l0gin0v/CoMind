import { useState } from 'react';
import { Plus, Pencil, Archive, RotateCcw, Check, X } from 'lucide-react';

const supportedColors = [
    { value: '#E05C4D', label: 'Красный' },
    { value: '#D98B2B', label: 'Оранжевый' },
    { value: '#4CAF50', label: 'Зелёный' },
    { value: '#26A69A', label: 'Бирюзовый' },
    { value: '#5C6BC0', label: 'Синий' },
    { value: '#AB47BC', label: 'Фиолетовый' },
    { value: '#78909C', label: 'Серый' },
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
    // Храним именно строку с хексом, а не объект
    const [color, setColor] = useState(supportedColors[0].value);
    const [editingTagId, setEditingTagId] = useState(null);
    const [editingName, setEditingName] = useState('');
    const [editingColor, setEditingColor] = useState(supportedColors[0].value);
    const [showArchived, setShowArchived] = useState(false);
    const [isBusy, setIsBusy] = useState(false);
    const [error, setError] = useState('');

    const closeCreate = () => {
        setIsCreating(false);
        setName('');
        setColor(supportedColors[0].value);
        setError('');
    };

    const handleCreate = async (event) => {
        event.preventDefault();

        if (!name.trim()) {
            setError('Введите название тега.');
            return;
        }

        if (isBusy) return;

        setIsBusy(true);
        setError('');

        try {
            await onCreate(name.trim(), color);
            closeCreate();
        } catch {
            setError('Не удалось создать тег.');
        } finally {
            setIsBusy(false);
        }
    };

    const startEditing = (tag) => {
        setIsCreating(false);
        setName('');
        setEditingTagId(tag.id);
        setEditingName(tag.name);
        setEditingColor(tag.color || supportedColors[0].value);
        setError('');
    };

    const handleUpdate = async (event) => {
        event.preventDefault();

        if (!editingName.trim()) {
            setError('Введите название тега.');
            return;
        }

        if (isBusy) return;

        const originalTag = tags.find(tag => tag.id === editingTagId);

        if (
            originalTag &&
            originalTag.name === editingName.trim() &&
            (originalTag.color || supportedColors[0].value) === editingColor
        ) {
            setEditingTagId(null);
            return;
        }

        setIsBusy(true);
        setError('');

        try {
            await onUpdate(editingTagId, editingName.trim(), editingColor);
            setEditingTagId(null);
        } catch {
            setError('Не удалось изменить тег.');
        } finally {
            setIsBusy(false);
        }
    };

    const handleArchive = async (tagId) => {
        if (isBusy) return;

        setIsBusy(true);
        setError('');

        try {
            await onArchive(tagId);
        } catch {
            setError('Не удалось архивировать тег. Возможно, он назначен заметке.');
        } finally {
            setIsBusy(false);
        }
    };

    const handleRestore = async (tagId) => {
        if (isBusy) return;

        setIsBusy(true);
        setError('');

        try {
            await onRestore(tagId);
        } catch {
            setError('Не удалось восстановить тег.');
        } finally {
            setIsBusy(false);
        }
    };

    const toggleArchived = async () => {
        if (isBusy) return;

        if (showArchived) {
            setShowArchived(false);
            setError('');
            return;
        }

        setIsBusy(true);
        setError('');

        try {
            await onLoadArchived();
            setShowArchived(true);
        } catch {
            setError('Не удалось загрузить архив тегов.');
        } finally {
            setIsBusy(false);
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
                        onClick={() => {
                            setIsCreating(value => !value);
                            setEditingTagId(null);
                            setError('');
                        }}
                        disabled={isBusy}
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
                        disabled={isBusy}
                    />

                    <div className="color-picker-row">
                        {supportedColors.map(item => (
                            <button
                                key={item.value}
                                type="button"
                                className={`color-swatch ${color === item.value ? 'selected' : ''}`}
                                style={{ backgroundColor: item.value }}
                                onClick={() => setColor(item.value)}
                                disabled={isBusy}
                                title={item.label}
                                aria-label={`Выбрать цвет ${item.label}`}
                            />
                        ))}
                    </div>

                    <div className="tag-form-actions">
                        <button type="submit" disabled={isBusy}>
                            Создать
                        </button>
                        <button
                            type="button"
                            className="secondary"
                            onClick={closeCreate}
                            disabled={isBusy}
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
                disabled={isBusy}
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
                                        disabled={isBusy}
                                        className="tag-edit-input"
                                    />

                                    <div className="color-picker-row">
                                        {supportedColors.map(item => (
                                            <button
                                                key={item.value}
                                                type="button"
                                                className={`color-swatch ${editingColor === item.value ? 'selected' : ''}`}
                                                style={{ backgroundColor: item.value }}
                                                onClick={() => setEditingColor(item.value)}
                                                disabled={isBusy}
                                                title={item.label}
                                                aria-label={`Выбрать цвет ${item.label}`}
                                            />
                                        ))}
                                    </div>

                                    <div className="tag-edit-actions">
                                        <button type="submit" aria-label="Сохранить" disabled={isBusy}>
                                            <Check size={16} />
                                        </button>
                                        <button
                                            type="button"
                                            aria-label="Отменить"
                                            onClick={() => setEditingTagId(null)}
                                            disabled={isBusy}
                                        >
                                            <X size={16} />
                                        </button>
                                    </div>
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
                                        disabled={isBusy}
                                    >
                                        <Pencil size={15} />
                                    </button>

                                    <button
                                        type="button"
                                        className="tag-action"
                                        onClick={() => handleArchive(tag.id)}
                                        aria-label={`Архивировать тег ${tag.name}`}
                                        title="Архивировать"
                                        disabled={isBusy}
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
                                disabled={isBusy}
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
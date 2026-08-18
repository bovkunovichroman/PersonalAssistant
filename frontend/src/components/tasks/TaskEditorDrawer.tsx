import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { CalendarDays, Eye, PencilLine, Pin, Plus, X } from 'lucide-react';
import { Drawer } from '@/components/ui/Drawer';
import { Markdown } from '@/lib/Markdown';
import { Spinner } from '@/components/ui/Spinner';
import { useCreateTag, useTagsQuery } from '@/hooks/useTags';
import { useCreateTask, useUpdateTask } from '@/hooks/useTasks';
import { haptic } from '@/lib/haptics';
import {
  cn,
  contrastText,
  datePreset,
  fromDateTimeLocalValue,
  priorityColor,
  toDateTimeLocalValue,
} from '@/lib/utils';
import { useUiStore } from '@/store/uiStore';
import { TASK_PRIORITIES, TASK_STATUSES, type SaveTaskPayload, type TaskPriority, type TaskStatus } from '@/types';

const TAG_COLORS = ['#5288c1', '#43a047', '#fb8c00', '#e53935', '#8e24aa', '#00897b', '#f06292', '#607d8b'];

export function TaskEditorDrawer() {
  const { t } = useTranslation();
  const editor = useUiStore((state) => state.editor);
  const closeEditor = useUiStore((state) => state.closeEditor);

  const { data: tags = [] } = useTagsQuery();
  const createTask = useCreateTask();
  const updateTask = useUpdateTask();
  const createTag = useCreateTag();

  const task = editor.task;
  const isEdit = Boolean(task);

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [priority, setPriority] = useState<TaskPriority>('Medium');
  const [status, setStatus] = useState<TaskStatus>('Todo');
  const [dueDate, setDueDate] = useState('');
  const [tagIds, setTagIds] = useState<string[]>([]);
  const [isPinned, setIsPinned] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [newTagName, setNewTagName] = useState('');
  const [newTagColor, setNewTagColor] = useState(TAG_COLORS[0]);
  const [tagFormOpen, setTagFormOpen] = useState(false);
  const [preview, setPreview] = useState(false);

  // Reset the form each time the drawer opens.
  useEffect(() => {
    if (!editor.open) return;

    setTitle(task?.title ?? '');
    setDescription(task?.description ?? '');
    setPriority(task?.priority ?? 'Medium');
    setStatus(task?.status ?? editor.presetStatus);
    setDueDate(toDateTimeLocalValue(task?.dueDate ?? null));
    setTagIds(task?.tags.map((tag) => tag.id) ?? []);
    setIsPinned(task?.isPinned ?? false);
    setError(null);
    setTagFormOpen(false);
    setPreview(false);
    setNewTagName('');
  }, [editor.open, editor.presetStatus, task]);

  const saving = createTask.isPending || updateTask.isPending;

  const submit = async () => {
    if (!title.trim()) {
      setError(t('task.titleRequired'));
      return;
    }

    const payload: SaveTaskPayload = {
      title: title.trim(),
      description: description.trim() ? description : null,
      isPinned,
      status,
      priority,
      dueDate: fromDateTimeLocalValue(dueDate),
      tagIds,
    };

    try {
      if (task) {
        await updateTask.mutateAsync({ id: task.id, payload });
      } else {
        await createTask.mutateAsync(payload);
      }
      haptic('medium');
      closeEditor();
    } catch {
      setError(t('errors.saveTask'));
    }
  };

  const addTag = async () => {
    const name = newTagName.trim();
    if (!name) return;

    try {
      const tag = await createTag.mutateAsync({ name, colorHex: newTagColor });
      setTagIds((current) => [...current, tag.id]);
      setNewTagName('');
      setTagFormOpen(false);
    } catch {
      setError(t('errors.tagExists'));
    }
  };

  return (
    <Drawer
      open={editor.open}
      onClose={closeEditor}
      title={isEdit ? t('task.editTitle') : t('task.createTitle')}
      footer={
        <div className="flex gap-2">
          <button type="button" className="tg-button-ghost flex-1 border border-line" onClick={closeEditor}>
            {t('task.cancel')}
          </button>
          <button type="button" className="tg-button flex-1" onClick={() => void submit()} disabled={saving}>
            {saving ? <Spinner className="h-4 w-4" /> : isEdit ? t('task.save') : t('task.create')}
          </button>
        </div>
      }
    >
      <div className="flex flex-col gap-4 pt-1">
        <div>
          <label className="mb-1 block text-xs font-medium uppercase tracking-wide text-muted">
            {t('task.title')}
          </label>
          <input
            className="tg-input"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
            placeholder={t('task.titlePlaceholder')}
            autoFocus
            maxLength={300}
          />
        </div>

        <div>
          <div className="mb-1 flex items-center justify-between">
            <label className="text-xs font-medium uppercase tracking-wide text-muted">
              {t('task.description')}
            </label>
            {description.trim() && (
              <button
                type="button"
                onClick={() => setPreview((value) => !value)}
                className="inline-flex items-center gap-1 text-sm text-accent"
              >
                {preview ? <PencilLine size={14} /> : <Eye size={14} />}
                {preview ? t('task.edit') : t('task.preview')}
              </button>
            )}
          </div>

          {preview ? (
            <div className="min-h-[96px] rounded-tg border border-line bg-panel px-3 py-2.5 text-[15px] text-ink">
              <Markdown content={description} />
            </div>
          ) : (
            <textarea
              className="tg-input min-h-[96px] resize-y"
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              placeholder={t('task.descriptionPlaceholder')}
              maxLength={20000}
            />
          )}
        </div>

        <div>
          <label className="mb-1.5 block text-xs font-medium uppercase tracking-wide text-muted">
            {t('priority.label')}
          </label>
          <div className="flex flex-wrap gap-2">
            {TASK_PRIORITIES.map((option) => (
              <button
                key={option}
                type="button"
                onClick={() => setPriority(option)}
                className={cn(
                  'rounded-tg border px-3 py-1.5 text-sm transition active:scale-98',
                  option === priority ? 'border-transparent text-white' : 'border-line text-ink hover:bg-hover',
                )}
                style={option === priority ? { backgroundColor: priorityColor[option] } : undefined}
              >
                {t(`priority.${option}`)}
              </button>
            ))}
          </div>
        </div>

        <div>
          <label className="mb-1.5 block text-xs font-medium uppercase tracking-wide text-muted">
            {t('task.status')}
          </label>
          <div className="flex flex-wrap gap-2">
            {TASK_STATUSES.map((option) => (
              <button
                key={option}
                type="button"
                onClick={() => setStatus(option)}
                className={cn(
                  'rounded-tg border px-3 py-1.5 text-sm transition active:scale-98',
                  option === status ? 'border-transparent bg-accent text-white' : 'border-line text-ink hover:bg-hover',
                )}
              >
                {t(`status.${option}`)}
              </button>
            ))}
          </div>
        </div>

        <div>
          <label className="mb-1.5 block text-xs font-medium uppercase tracking-wide text-muted">
            {t('task.dueDate')}
          </label>

          <div className="mb-2 flex flex-wrap gap-2">
            <PresetButton label={t('dates.today')} onClick={() => setDueDate(toDateTimeLocalValue(datePreset('today').toISOString()))} />
            <PresetButton label={t('dates.tomorrow')} onClick={() => setDueDate(toDateTimeLocalValue(datePreset('tomorrow').toISOString()))} />
            <PresetButton label={t('dates.nextWeek')} onClick={() => setDueDate(toDateTimeLocalValue(datePreset('nextWeek').toISOString()))} />
            <PresetButton label={t('dates.noDate')} onClick={() => setDueDate('')} active={!dueDate} />
          </div>

          <div className="relative">
            <CalendarDays size={16} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-muted" />
            <input
              type="datetime-local"
              className="tg-input pl-9"
              value={dueDate}
              onChange={(event) => setDueDate(event.target.value)}
            />
          </div>
        </div>

        <div>
          <div className="mb-1.5 flex items-center justify-between">
            <label className="text-xs font-medium uppercase tracking-wide text-muted">{t('task.tags')}</label>
            <button
              type="button"
              onClick={() => setTagFormOpen((open) => !open)}
              className="inline-flex items-center gap-1 text-sm text-accent"
            >
              <Plus size={14} />
              {t('actions.add')}
            </button>
          </div>

          {tagFormOpen && (
            <div className="mb-2 rounded-tg border border-line p-2">
              <input
                className="tg-input mb-2"
                value={newTagName}
                onChange={(event) => setNewTagName(event.target.value)}
                placeholder={t('settings.tagName')}
                maxLength={60}
              />
              <div className="flex items-center justify-between gap-2">
                <div className="flex flex-wrap gap-1.5">
                  {TAG_COLORS.map((color) => (
                    <button
                      key={color}
                      type="button"
                      onClick={() => setNewTagColor(color)}
                      className={cn(
                        'h-6 w-6 rounded-full transition active:scale-98',
                        color === newTagColor && 'ring-2 ring-accent ring-offset-2 ring-offset-panel',
                      )}
                      style={{ backgroundColor: color }}
                      aria-label={color}
                    />
                  ))}
                </div>
                <button type="button" className="tg-button px-3 py-1.5 text-sm" onClick={() => void addTag()}>
                  {t('actions.add')}
                </button>
              </div>
            </div>
          )}

          {tags.length === 0 && !tagFormOpen ? (
            <p className="text-sm text-muted">{t('task.noTags')}</p>
          ) : (
            <div className="flex flex-wrap gap-2">
              {tags.map((tag) => {
                const selected = tagIds.includes(tag.id);
                return (
                  <button
                    key={tag.id}
                    type="button"
                    onClick={() =>
                      setTagIds((current) =>
                        current.includes(tag.id) ? current.filter((id) => id !== tag.id) : [...current, tag.id],
                      )
                    }
                    className={cn(
                      'inline-flex items-center gap-1 rounded-full px-3 py-1 text-sm transition active:scale-98',
                      !selected && 'border border-line text-ink hover:bg-hover',
                    )}
                    style={selected ? { backgroundColor: tag.colorHex, color: contrastText(tag.colorHex) } : undefined}
                  >
                    {tag.name}
                    {selected && <X size={12} />}
                  </button>
                );
              })}
            </div>
          )}
        </div>

        <button
          type="button"
          onClick={() => setIsPinned((value) => !value)}
          className={cn(
            'flex items-center justify-between rounded-tg border border-line px-3 py-2.5 transition active:scale-98',
            isPinned ? 'text-accent' : 'text-ink',
          )}
        >
          <span className="inline-flex items-center gap-2 text-[15px]">
            <Pin size={16} />
            {t('task.pinned')}
          </span>
          <span
            className={cn(
              'relative h-6 w-11 rounded-full transition',
              isPinned ? 'bg-accent' : 'bg-muted/40',
            )}
          >
            <span
              className={cn(
                'absolute top-0.5 h-5 w-5 rounded-full bg-white transition-all',
                isPinned ? 'left-[22px]' : 'left-0.5',
              )}
            />
          </span>
        </button>

        {error && <p className="text-sm text-priority-urgent">{error}</p>}
      </div>
    </Drawer>
  );
}

function PresetButton({ label, onClick, active }: { label: string; onClick: () => void; active?: boolean }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        'rounded-full border border-line px-3 py-1 text-sm transition active:scale-98 hover:bg-hover',
        active && 'border-accent text-accent',
      )}
    >
      {label}
    </button>
  );
}

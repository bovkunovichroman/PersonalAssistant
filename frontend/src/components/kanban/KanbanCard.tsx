import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import { GripVertical, MoreVertical, Pin } from 'lucide-react';
import { DueDateBadge, PriorityDot, TagChip } from '@/components/tasks/Badges';
import { cn } from '@/lib/utils';
import type { Task } from '@/types';

interface KanbanCardProps {
  task: Task;
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
}

export function KanbanCard({ task, onOpen, onActions }: KanbanCardProps) {
  const { attributes, listeners, setNodeRef, transform, transition, isDragging } = useSortable({
    id: task.id,
    data: { type: 'task', status: task.status },
  });

  return (
    <div
      ref={setNodeRef}
      style={{ transform: CSS.Translate.toString(transform), transition }}
      className={cn(
        'tg-card group flex items-start gap-1.5 p-2.5 shadow-sm transition',
        isDragging && 'opacity-40',
      )}
    >
      {/* Drag handle keeps taps on the card body free for opening the task. */}
      <button
        type="button"
        className="mt-0.5 cursor-grab touch-none text-muted/60 active:cursor-grabbing"
        aria-label="drag"
        {...attributes}
        {...listeners}
      >
        <GripVertical size={16} />
      </button>

      <button type="button" onClick={() => onOpen(task)} className="min-w-0 flex-1 text-left">
        <div className="flex items-center gap-1.5">
          <PriorityDot priority={task.priority} />
          <span
            className={cn(
              'line-clamp-2 text-sm leading-snug',
              task.status === 'Done' ? 'text-muted line-through' : 'text-ink',
            )}
          >
            {task.title}
          </span>
          {task.isPinned && <Pin size={12} className="shrink-0 text-accent" />}
        </div>

        {(task.dueDate || task.tags.length > 0) && (
          <div className="mt-1.5 flex flex-wrap items-center gap-1">
            {task.dueDate && <DueDateBadge dueDate={task.dueDate} done={task.status === 'Done'} />}
            {task.tags.map((tag) => (
              <TagChip key={tag.id} tag={tag} />
            ))}
          </div>
        )}
      </button>

      <button
        type="button"
        onClick={() => onActions(task)}
        className="tg-icon-button h-7 w-7 shrink-0"
        aria-label="actions"
      >
        <MoreVertical size={16} />
      </button>
    </div>
  );
}

/** Static copy of a card used inside the drag overlay. */
export function KanbanCardPreview({ task }: { task: Task }) {
  return (
    <div className="tg-card flex items-start gap-1.5 p-2.5 shadow-xl ring-1 ring-accent">
      <GripVertical size={16} className="mt-0.5 text-muted/60" />
      <div className="min-w-0 flex-1">
        <div className="flex items-center gap-1.5">
          <PriorityDot priority={task.priority} />
          <span className="line-clamp-2 text-sm leading-snug text-ink">{task.title}</span>
        </div>
      </div>
    </div>
  );
}

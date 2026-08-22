import { useRef } from 'react';
import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import { GripVertical, MoreVertical, Pin } from 'lucide-react';
import { DueDateBadge, PriorityDot, TagChip } from '@/components/tasks/Badges';
import { cn } from '@/lib/utils';
import type { Task } from '@/types';

/** Matches the MouseSensor activation distance so a click is never read as a drag. */
const DRAG_SLOP_PX = 6;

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

  // Where the press went down, so a drag that ends back over the card does not
  // also open it: the browser still fires a click after the pointer moved.
  const pressOrigin = useRef<{ x: number; y: number } | null>(null);

  const handleClick = (event: React.MouseEvent) => {
    const origin = pressOrigin.current;
    pressOrigin.current = null;

    if (origin && Math.hypot(event.clientX - origin.x, event.clientY - origin.y) > DRAG_SLOP_PX) {
      return;
    }

    onOpen(task);
  };

  /** Keeps a press on the actions button from also starting a card drag. */
  const swallowPress = (event: React.SyntheticEvent) => event.stopPropagation();

  return (
    // The whole card is the drag handle, the way a Jira or GitLab board behaves.
    // touch-manipulation rather than touch-none: the TouchSensor waits out a hold
    // before it claims the gesture, so a plain swipe still scrolls the column.
    <div
      ref={setNodeRef}
      style={{ transform: CSS.Translate.toString(transform), transition }}
      className={cn(
        'tg-card group flex touch-manipulation select-none items-start gap-1.5 p-2.5 shadow-sm transition',
        'cursor-grab active:cursor-grabbing',
        isDragging && 'opacity-40',
      )}
      onPointerDown={(event) => {
        pressOrigin.current = { x: event.clientX, y: event.clientY };
      }}
      onClick={handleClick}
      {...attributes}
      {...listeners}
    >
      <GripVertical size={16} className="mt-0.5 shrink-0 text-muted/50 group-hover:text-muted" aria-hidden="true" />

      <div className="min-w-0 flex-1 text-left">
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
      </div>

      <button
        type="button"
        onPointerDown={swallowPress}
        onMouseDown={swallowPress}
        onTouchStart={swallowPress}
        onClick={(event) => {
          event.stopPropagation();
          onActions(task);
        }}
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

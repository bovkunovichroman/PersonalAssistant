import { Check, MoreVertical, Pin } from 'lucide-react';
import { DueDateBadge, PriorityDot, TagChip } from './Badges';
import { haptic } from '@/lib/haptics';
import { cn, markdownToPlainText } from '@/lib/utils';
import type { Task } from '@/types';

interface TaskRowProps {
  task: Task;
  onToggleDone: (task: Task) => void;
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
}

export function TaskRow({ task, onToggleDone, onOpen, onActions }: TaskRowProps) {
  const done = task.status === 'Done';

  return (
    <li className="group flex items-start gap-3 border-b border-line px-4 py-3 transition last:border-b-0 hover:bg-hover">
      <button
        type="button"
        onClick={() => {
          haptic('medium');
          onToggleDone(task);
        }}
        aria-label={task.title}
        className={cn(
          'mt-0.5 flex h-6 w-6 shrink-0 items-center justify-center rounded-full border-2 transition active:scale-98',
          done ? 'border-accent bg-accent text-white' : 'border-muted/50 text-transparent hover:border-accent',
        )}
      >
        <Check size={14} className={done ? 'animate-check-pop' : ''} strokeWidth={3} />
      </button>

      <button type="button" onClick={() => onOpen(task)} className="min-w-0 flex-1 text-left">
        <div className="flex items-center gap-1.5">
          <PriorityDot priority={task.priority} />
          <span
            className={cn(
              'truncate text-[15px] leading-snug',
              done ? 'text-muted line-through' : 'text-ink',
            )}
          >
            {task.title}
          </span>
          {task.isPinned && <Pin size={13} className="shrink-0 text-accent" />}
        </div>

        {task.description && (
          <p className="mt-0.5 line-clamp-1 text-[13px] text-muted">{markdownToPlainText(task.description)}</p>
        )}

        {(task.dueDate || task.tags.length > 0) && (
          <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
            {task.dueDate && <DueDateBadge dueDate={task.dueDate} done={done} />}
            {task.tags.map((tag) => (
              <TagChip key={tag.id} tag={tag} />
            ))}
          </div>
        )}
      </button>

      <button
        type="button"
        onClick={() => onActions(task)}
        className="tg-icon-button shrink-0"
        aria-label="actions"
      >
        <MoreVertical size={18} />
      </button>
    </li>
  );
}

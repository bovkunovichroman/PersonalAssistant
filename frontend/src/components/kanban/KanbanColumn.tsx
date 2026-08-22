import { useDroppable } from '@dnd-kit/core';
import { SortableContext, verticalListSortingStrategy } from '@dnd-kit/sortable';
import { useTranslation } from 'react-i18next';
import { Plus } from 'lucide-react';
import { KanbanCard } from './KanbanCard';
import { cn } from '@/lib/utils';
import type { Task, TaskStatus } from '@/types';

interface KanbanColumnProps {
  status: TaskStatus;
  tasks: Task[];
  /** True while any card on the board is being dragged. */
  dragging: boolean;
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
  onAdd: (status: TaskStatus) => void;
}

export function KanbanColumn({ status, tasks, dragging, onOpen, onActions, onAdd }: KanbanColumnProps) {
  const { t } = useTranslation();
  const { setNodeRef, isOver } = useDroppable({ id: status, data: { type: 'column', status } });

  return (
    <section
      className={cn(
        'flex h-full w-[85vw] shrink-0 snap-center flex-col rounded-tg bg-panel/60 transition-colors sm:w-auto sm:flex-1 sm:snap-align-none',
        isOver && 'bg-hover/40 ring-2 ring-accent/60',
      )}
    >
      <header className="flex items-center justify-between gap-2 px-3 py-2.5">
        <div className="flex items-center gap-2">
          <h2 className="text-sm font-semibold text-ink">{t(`status.${status}`)}</h2>
          <span className="rounded-full bg-hover px-2 py-0.5 text-xs text-muted">{tasks.length}</span>
        </div>
        <button type="button" className="tg-icon-button h-7 w-7" onClick={() => onAdd(status)} aria-label="add">
          <Plus size={16} />
        </button>
      </header>

      <div ref={setNodeRef} className="flex min-h-[120px] flex-1 flex-col gap-2 overflow-y-auto px-2 pb-3">
        <SortableContext items={tasks.map((task) => task.id)} strategy={verticalListSortingStrategy}>
          {tasks.map((task) => (
            <KanbanCard key={task.id} task={task} onOpen={onOpen} onActions={onActions} />
          ))}
        </SortableContext>

        {tasks.length === 0 && (
          <div
            className={cn(
              'flex flex-1 items-center justify-center rounded-tg border border-dashed py-8 text-xs transition-colors',
              // While dragging, an empty column reads as a target rather than as a message.
              dragging ? 'border-accent/60 text-accent' : 'border-line text-muted',
            )}
          >
            {dragging ? t('empty.dropHere') : t('empty.column')}
          </div>
        )}
      </div>
    </section>
  );
}

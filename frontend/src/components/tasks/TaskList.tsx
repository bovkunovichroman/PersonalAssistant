import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Inbox } from 'lucide-react';
import { TaskRow } from './TaskRow';
import { Spinner } from '@/components/ui/Spinner';
import { cn } from '@/lib/utils';
import type { Task, ViewFilter } from '@/types';

interface TaskListProps {
  tasks: Task[];
  loading: boolean;
  error: boolean;
  filter: ViewFilter;
  searching: boolean;
  onToggleDone: (task: Task) => void;
  onOpen: (task: Task) => void;
  onActions: (task: Task) => void;
  onRetry: () => void;
}

export function TaskList({
  tasks,
  loading,
  error,
  filter,
  searching,
  onToggleDone,
  onOpen,
  onActions,
  onRetry,
}: TaskListProps) {
  const { t } = useTranslation();

  if (loading && tasks.length === 0) {
    return (
      <div className="flex flex-1 items-center justify-center py-16 text-muted">
        <Spinner />
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex flex-col items-center justify-center gap-3 py-16 text-center">
        <p className="text-sm text-muted">{t('errors.loadTasks')}</p>
        <button type="button" className="tg-button" onClick={onRetry}>
          {t('actions.retry')}
        </button>
      </div>
    );
  }

  if (tasks.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center gap-2 py-20 text-center">
        <Inbox size={40} className="text-muted/50" />
        <p className="text-[15px] text-ink">{searching ? t('empty.search') : t(`empty.${filter}`)}</p>
        {!searching && filter === 'all' && <p className="text-sm text-muted">{t('empty.allHint')}</p>}
      </div>
    );
  }

  const pinned = tasks.filter((task) => task.isPinned);
  const rest = tasks.filter((task) => !task.isPinned);

  return (
    <div className={cn('pb-4', loading && 'opacity-70 transition-opacity')}>
      {pinned.length > 0 && filter !== 'pinned' && (
        <Section title={t('filters.pinned')}>
          {pinned.map((task) => (
            <TaskRow
              key={task.id}
              task={task}
              onToggleDone={onToggleDone}
              onOpen={onOpen}
              onActions={onActions}
            />
          ))}
        </Section>
      )}

      {(filter === 'pinned' ? tasks : rest).length > 0 && (
        <ul className="tg-card mx-2 mt-2 overflow-hidden sm:mx-0">
          {(filter === 'pinned' ? tasks : rest).map((task) => (
            <TaskRow key={task.id} task={task} onToggleDone={onToggleDone} onOpen={onOpen} onActions={onActions} />
          ))}
        </ul>
      )}
    </div>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="mt-2">
      <p className="px-4 pb-1 text-xs font-medium uppercase tracking-wide text-muted sm:px-1">{title}</p>
      <ul className="tg-card mx-2 overflow-hidden sm:mx-0">{children}</ul>
    </div>
  );
}

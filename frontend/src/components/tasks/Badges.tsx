import { useTranslation } from 'react-i18next';
import { CalendarClock } from 'lucide-react';
import { cn, contrastText, describeDueDate, priorityColor } from '@/lib/utils';
import type { Language, Tag, TaskPriority } from '@/types';

export function PriorityDot({ priority, className }: { priority: TaskPriority; className?: string }) {
  return (
    <span
      className={cn('inline-block h-2 w-2 shrink-0 rounded-full', className)}
      style={{ backgroundColor: priorityColor[priority] }}
      aria-hidden="true"
    />
  );
}

export function PriorityBadge({ priority }: { priority: TaskPriority }) {
  const { t } = useTranslation();
  const color = priorityColor[priority];

  return (
    <span
      className="inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-medium"
      style={{ backgroundColor: `${color}22`, color }}
    >
      <PriorityDot priority={priority} />
      {t(`priority.${priority}`)}
    </span>
  );
}

export function TagChip({ tag, onClick }: { tag: Tag; onClick?: () => void }) {
  const content = (
    <span
      className="inline-flex items-center rounded-full px-2 py-0.5 text-[11px] font-medium"
      style={{ backgroundColor: tag.colorHex, color: contrastText(tag.colorHex) }}
    >
      {tag.name}
    </span>
  );

  if (!onClick) return content;

  return (
    <button type="button" onClick={onClick} className="transition active:scale-98">
      {content}
    </button>
  );
}

export function DueDateBadge({ dueDate, done }: { dueDate: string; done: boolean }) {
  const { t, i18n } = useTranslation();

  const info = describeDueDate(dueDate, i18n.language as Language, {
    today: t('dates.today'),
    tomorrow: t('dates.tomorrow'),
    at: t('dates.at'),
  });

  const overdue = info.isOverdue && !done;

  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-medium',
        overdue ? 'bg-priority-urgent/15 text-priority-urgent' : 'bg-hover text-muted',
      )}
      title={overdue ? t('dates.overdue') : t('dates.due')}
    >
      <CalendarClock size={12} />
      {info.label}
    </span>
  );
}

import { useState, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Copy, Pencil, Pin, PinOff, Trash2 } from 'lucide-react';
import { ConfirmDialog } from '@/components/ui/ConfirmDialog';
import { Drawer } from '@/components/ui/Drawer';
import { useDeleteTask, useDuplicateTask, useTogglePin, useUpdateTaskStatus } from '@/hooks/useTasks';
import { haptic } from '@/lib/haptics';
import { useUiStore } from '@/store/uiStore';
import { TASK_STATUSES, type Task } from '@/types';
import { cn } from '@/lib/utils';

interface TaskActionsSheetProps {
  task: Task | null;
  onClose: () => void;
}

export function TaskActionsSheet({ task, onClose }: TaskActionsSheetProps) {
  const { t } = useTranslation();
  const openEditor = useUiStore((state) => state.openEditor);

  const togglePin = useTogglePin();
  const duplicate = useDuplicateTask();
  const updateStatus = useUpdateTaskStatus();
  const remove = useDeleteTask();

  const [confirmOpen, setConfirmOpen] = useState(false);

  if (!task) return null;

  const run = (action: () => void) => {
    haptic('light');
    action();
    onClose();
  };

  return (
    <>
      <Drawer open={Boolean(task) && !confirmOpen} onClose={onClose} title={task.title} compact>
        <div className="flex flex-col gap-1 pt-1">
          <ActionButton icon={<Pencil size={18} />} label={t('actions.edit')} onClick={() => run(() => openEditor(task))} />

          <ActionButton
            icon={task.isPinned ? <PinOff size={18} /> : <Pin size={18} />}
            label={task.isPinned ? t('actions.unpin') : t('actions.pin')}
            onClick={() => run(() => togglePin.mutate(task.id))}
          />

          <ActionButton
            icon={<Copy size={18} />}
            label={t('actions.duplicate')}
            onClick={() => run(() => duplicate.mutate(task.id))}
          />

          <div className="mt-2 border-t border-line pt-3">
            <p className="mb-2 px-1 text-xs uppercase tracking-wide text-muted">{t('actions.moveTo')}</p>
            <div className="flex flex-wrap gap-2">
              {TASK_STATUSES.map((status) => (
                <button
                  key={status}
                  type="button"
                  disabled={status === task.status}
                  onClick={() => run(() => updateStatus.mutate({ id: task.id, status }))}
                  className={cn(
                    'rounded-tg border border-line px-3 py-1.5 text-sm transition active:scale-98',
                    status === task.status ? 'bg-accent text-white' : 'text-ink hover:bg-hover',
                  )}
                >
                  {t(`status.${status}`)}
                </button>
              ))}
            </div>
          </div>

          <div className="mt-3 border-t border-line pt-2">
            <ActionButton
              icon={<Trash2 size={18} />}
              label={t('actions.delete')}
              destructive
              onClick={() => setConfirmOpen(true)}
            />
          </div>
        </div>
      </Drawer>

      <ConfirmDialog
        open={confirmOpen}
        title={t('confirm.deleteTaskTitle')}
        body={t('confirm.deleteTaskBody', { title: task.title })}
        confirmLabel={t('actions.delete')}
        onCancel={() => setConfirmOpen(false)}
        onConfirm={() => {
          haptic('medium');
          remove.mutate(task.id);
          setConfirmOpen(false);
          onClose();
        }}
      />
    </>
  );
}

function ActionButton({
  icon,
  label,
  onClick,
  destructive,
}: {
  icon: ReactNode;
  label: string;
  onClick: () => void;
  destructive?: boolean;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        'flex w-full items-center gap-3 rounded-tg px-3 py-3 text-left text-[15px] transition active:scale-98 hover:bg-hover',
        destructive ? 'text-priority-urgent' : 'text-ink',
      )}
    >
      {icon}
      {label}
    </button>
  );
}

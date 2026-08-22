import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { KanbanSquare, List, Plus, Settings } from 'lucide-react';
import { haptic } from '@/lib/haptics';
import { cn } from '@/lib/utils';
import { useUiStore } from '@/store/uiStore';

/** Bottom navigation for phones; the desktop layout keeps everything in the header. */
export function BottomNav() {
  const { t } = useTranslation();
  const { viewMode, setViewMode, setSettingsOpen, openEditor } = useUiStore();

  return (
    <nav className="safe-bottom safe-x z-30 shrink-0 border-t border-line bg-panel/95 backdrop-blur sm:hidden">
      <div className="flex h-14 items-center justify-around px-2">
        <NavButton
          active={viewMode === 'list'}
          label={t('nav.list')}
          icon={<List size={20} />}
          onClick={() => setViewMode('list')}
        />

        <NavButton
          active={viewMode === 'kanban'}
          label={t('nav.kanban')}
          icon={<KanbanSquare size={20} />}
          onClick={() => setViewMode('kanban')}
        />

        <NavButton
          active={false}
          label={t('nav.newTask')}
          icon={<Plus size={20} />}
          onClick={() => {
            haptic('medium');
            openEditor(null);
          }}
        />

        <NavButton
          active={false}
          label={t('settings.title')}
          icon={<Settings size={20} />}
          onClick={() => setSettingsOpen(true)}
        />
      </div>
    </nav>
  );
}

function NavButton({
  active,
  label,
  icon,
  onClick,
}: {
  active: boolean;
  label: string;
  icon: ReactNode;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        'flex flex-1 flex-col items-center gap-0.5 py-1 text-[10px] font-medium transition active:scale-98',
        active ? 'text-accent' : 'text-muted',
      )}
    >
      {icon}
      {label}
    </button>
  );
}

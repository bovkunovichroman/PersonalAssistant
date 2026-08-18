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
      <div className="relative flex h-14 items-center justify-around px-2">
        <NavButton
          active={viewMode === 'list'}
          label={t('nav.list')}
          icon={<List size={20} />}
          onClick={() => setViewMode('list')}
        />

        <div className="w-16" aria-hidden="true" />

        <NavButton
          active={viewMode === 'kanban'}
          label={t('nav.kanban')}
          icon={<KanbanSquare size={20} />}
          onClick={() => setViewMode('kanban')}
        />

        <NavButton
          active={false}
          label={t('settings.title')}
          icon={<Settings size={20} />}
          onClick={() => setSettingsOpen(true)}
        />

        <button
          type="button"
          onClick={() => {
            haptic('medium');
            openEditor(null);
          }}
          aria-label={t('nav.newTask')}
          className="absolute -top-5 left-1/2 flex h-12 w-12 -translate-x-1/2 items-center justify-center rounded-full
                     bg-accent text-white shadow-lg transition active:scale-98 hover:bg-accent-hover"
        >
          <Plus size={24} />
        </button>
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

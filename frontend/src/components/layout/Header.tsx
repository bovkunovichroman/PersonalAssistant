import { useEffect, useRef, useState, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { KanbanSquare, List, Moon, Search, Settings, Sun, X } from 'lucide-react';
import { Segmented } from '@/components/ui/Segmented';
import { useUpdateSettings } from '@/hooks/useSettings';
import { persistLanguage } from '@/i18n';
import { cn } from '@/lib/utils';
import { useUiStore } from '@/store/uiStore';
import type { Language, ViewMode } from '@/types';

export function Header() {
  const { t, i18n } = useTranslation();
  const { viewMode, setViewMode, search, setSearch, theme, setTheme, setSettingsOpen } = useUiStore();
  const updateSettings = useUpdateSettings();

  const [searchOpen, setSearchOpen] = useState(false);
  const searchRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (searchOpen) searchRef.current?.focus();
  }, [searchOpen]);

  const toggleTheme = () => {
    const next = theme === 'dark' ? 'light' : 'dark';
    setTheme(next);
    updateSettings.mutate({ theme: next });
  };

  const toggleLanguage = () => {
    const next: Language = i18n.language === 'ru' ? 'en' : 'ru';
    void i18n.changeLanguage(next);
    persistLanguage(next);
    updateSettings.mutate({ language: next });
  };

  const viewOptions: Array<{ value: ViewMode; label: string; icon: ReactNode }> = [
    { value: 'list', label: t('nav.list'), icon: <List size={15} /> },
    { value: 'kanban', label: t('nav.kanban'), icon: <KanbanSquare size={15} /> },
  ];

  return (
    <header className="safe-top safe-x z-30 shrink-0 border-b border-line bg-panel/95 backdrop-blur">
      <div className="mx-auto flex h-14 max-w-5xl items-center gap-2 px-3">
        {searchOpen ? (
          <div className="flex flex-1 items-center gap-2">
            <Search size={18} className="text-muted" />
            <input
              ref={searchRef}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder={t('filters.searchPlaceholder')}
              className="w-full bg-transparent text-[15px] text-ink outline-none placeholder:text-muted"
            />
            <button
              type="button"
              className="tg-icon-button"
              onClick={() => {
                setSearch('');
                setSearchOpen(false);
              }}
              aria-label={t('actions.close')}
            >
              <X size={18} />
            </button>
          </div>
        ) : (
          <>
            <h1 className="flex-1 truncate text-[17px] font-semibold text-ink">{t('app.title')}</h1>

            <Segmented
              className="hidden sm:inline-flex"
              value={viewMode}
              options={viewOptions}
              onChange={setViewMode}
            />

            <button
              type="button"
              className="tg-icon-button"
              onClick={() => setSearchOpen(true)}
              aria-label={t('nav.search')}
            >
              <Search size={19} />
            </button>

            <button
              type="button"
              className={cn('tg-icon-button text-xs font-semibold')}
              onClick={toggleLanguage}
              aria-label={t('settings.language')}
            >
              {i18n.language === 'ru' ? 'RU' : 'EN'}
            </button>

            <button type="button" className="tg-icon-button" onClick={toggleTheme} aria-label={t('settings.theme')}>
              {theme === 'dark' ? <Sun size={19} /> : <Moon size={19} />}
            </button>

            <button
              type="button"
              className="tg-icon-button hidden sm:inline-flex"
              onClick={() => setSettingsOpen(true)}
              aria-label={t('settings.title')}
            >
              <Settings size={19} />
            </button>
          </>
        )}
      </div>
    </header>
  );
}

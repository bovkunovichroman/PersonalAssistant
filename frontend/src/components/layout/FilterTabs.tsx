import { useTranslation } from 'react-i18next';
import { useTagsQuery } from '@/hooks/useTags';
import { cn, contrastText } from '@/lib/utils';
import { useUiStore } from '@/store/uiStore';
import type { ViewFilter } from '@/types';

const FILTERS: ViewFilter[] = ['all', 'today', 'upcoming', 'pinned', 'completed'];

export function FilterTabs({ showStatusFilters }: { showStatusFilters: boolean }) {
  const { t } = useTranslation();
  const { filter, setFilter, tagFilter, setTagFilter } = useUiStore();
  const { data: tags = [] } = useTagsQuery();

  return (
    <div className="safe-x z-20 shrink-0 border-b border-line bg-app/95 backdrop-blur">
      <div className="mx-auto max-w-5xl">
        {showStatusFilters && (
          <div className="no-scrollbar flex gap-2 overflow-x-auto px-3 py-2">
            {FILTERS.map((option) => (
              <button
                key={option}
                type="button"
                onClick={() => setFilter(option)}
                className={cn(
                  'shrink-0 rounded-full px-3 py-1.5 text-sm font-medium transition active:scale-98',
                  option === filter ? 'bg-accent text-white' : 'bg-panel text-muted hover:text-ink',
                )}
              >
                {t(`filters.${option}`)}
              </button>
            ))}
          </div>
        )}

        {tags.length > 0 && (
          <div className="no-scrollbar flex gap-2 overflow-x-auto px-3 pb-2 pt-1">
            <button
              type="button"
              onClick={() => setTagFilter(null)}
              className={cn(
                'shrink-0 rounded-full border px-3 py-1 text-xs font-medium transition active:scale-98',
                tagFilter === null ? 'border-accent text-accent' : 'border-line text-muted',
              )}
            >
              {t('filters.allTags')}
            </button>

            {tags.map((tag) => {
              const active = tagFilter === tag.id;
              return (
                <button
                  key={tag.id}
                  type="button"
                  onClick={() => setTagFilter(active ? null : tag.id)}
                  className={cn(
                    'shrink-0 rounded-full px-3 py-1 text-xs font-medium transition active:scale-98',
                    !active && 'border border-line text-muted hover:text-ink',
                  )}
                  style={active ? { backgroundColor: tag.colorHex, color: contrastText(tag.colorHex) } : undefined}
                >
                  {tag.name}
                </button>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}

import { useState, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Check, LogOut, Pencil, Trash2 } from 'lucide-react';
import { ConfirmDialog } from '@/components/ui/ConfirmDialog';
import { Drawer } from '@/components/ui/Drawer';
import { authApi } from '@/api/endpoints';
import { useCreateTag, useDeleteTag, useTagsQuery, useUpdateTag } from '@/hooks/useTags';
import { useSettingsQuery, useUpdateSettings } from '@/hooks/useSettings';
import { persistLanguage } from '@/i18n';
import { cn, contrastText } from '@/lib/utils';
import { useAuthStore } from '@/store/authStore';
import { useUiStore } from '@/store/uiStore';
import type { Language, Tag, Theme } from '@/types';

const AUTO_LOCK_OPTIONS = [0, 5, 15, 30, 60];
const TAG_COLORS = ['#5288c1', '#43a047', '#fb8c00', '#e53935', '#8e24aa', '#00897b', '#f06292', '#607d8b'];
const APP_VERSION = '1.0.0';

export function SettingsSheet() {
  const { t, i18n } = useTranslation();
  const open = useUiStore((state) => state.settingsOpen);
  const setOpen = useUiStore((state) => state.setSettingsOpen);
  const theme = useUiStore((state) => state.theme);
  const setTheme = useUiStore((state) => state.setTheme);
  const signOut = useAuthStore((state) => state.signOut);

  const { data: settings } = useSettingsQuery(open);
  const updateSettings = useUpdateSettings();

  const { data: tags = [] } = useTagsQuery();
  const createTag = useCreateTag();
  const updateTag = useUpdateTag();
  const deleteTag = useDeleteTag();

  const [tagDraft, setTagDraft] = useState<{ id: string | null; name: string; color: string }>({
    id: null,
    name: '',
    color: TAG_COLORS[0],
  });
  const [tagToDelete, setTagToDelete] = useState<Tag | null>(null);
  const [tagError, setTagError] = useState<string | null>(null);

  const [pinForm, setPinForm] = useState({ current: '', next: '' });
  const [pinMessage, setPinMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null);

  const autoLock = settings?.autoLockMinutes ?? 15;

  const applyLanguage = (language: Language) => {
    void i18n.changeLanguage(language);
    persistLanguage(language);
    updateSettings.mutate({ language });
  };

  const applyTheme = (next: Theme) => {
    setTheme(next);
    updateSettings.mutate({ theme: next });
  };

  const submitTag = async () => {
    const name = tagDraft.name.trim();
    if (!name) return;

    setTagError(null);

    try {
      if (tagDraft.id) {
        await updateTag.mutateAsync({ id: tagDraft.id, name, colorHex: tagDraft.color });
      } else {
        await createTag.mutateAsync({ name, colorHex: tagDraft.color });
      }
      setTagDraft({ id: null, name: '', color: TAG_COLORS[0] });
    } catch {
      setTagError(t('errors.tagExists'));
    }
  };

  const submitPin = async () => {
    setPinMessage(null);

    if (!/^\d{4,6}$/.test(pinForm.next)) {
      setPinMessage({ type: 'error', text: t('auth.tooShort') });
      return;
    }

    try {
      await authApi.changePin(pinForm.current, pinForm.next);
      setPinForm({ current: '', next: '' });
      setPinMessage({ type: 'ok', text: t('auth.pinChanged') });
    } catch {
      setPinMessage({ type: 'error', text: t('auth.invalidPin') });
    }
  };

  return (
    <>
      <Drawer open={open && !tagToDelete} onClose={() => setOpen(false)} title={t('settings.title')}>
        <div className="flex flex-col gap-6 pt-1">
          <Section title={t('settings.language')}>
            <div className="flex gap-2">
              {(['ru', 'en'] as Language[]).map((language) => (
                <Choice
                  key={language}
                  active={i18n.language === language}
                  label={language === 'ru' ? 'Русский' : 'English'}
                  onClick={() => applyLanguage(language)}
                />
              ))}
            </div>
          </Section>

          <Section title={t('settings.theme')}>
            <div className="flex gap-2">
              <Choice active={theme === 'dark'} label={t('settings.themeDark')} onClick={() => applyTheme('dark')} />
              <Choice active={theme === 'light'} label={t('settings.themeLight')} onClick={() => applyTheme('light')} />
            </div>
          </Section>

          <Section title={t('settings.autoLock')}>
            <div className="flex flex-wrap gap-2">
              {AUTO_LOCK_OPTIONS.map((minutes) => (
                <Choice
                  key={minutes}
                  active={autoLock === minutes}
                  label={minutes === 0 ? t('settings.autoLockOff') : t('settings.autoLockMinutes', { count: minutes })}
                  onClick={() => updateSettings.mutate({ autoLockMinutes: minutes })}
                />
              ))}
            </div>
          </Section>

          <Section title={t('settings.tags')}>
            <div className="flex flex-col gap-2">
              {tags.map((tag) => (
                <div key={tag.id} className="flex items-center gap-2 rounded-tg border border-line px-3 py-2">
                  <span
                    className="rounded-full px-2 py-0.5 text-xs font-medium"
                    style={{ backgroundColor: tag.colorHex, color: contrastText(tag.colorHex) }}
                  >
                    {tag.name}
                  </span>
                  <div className="flex-1" />
                  <button
                    type="button"
                    className="tg-icon-button h-8 w-8"
                    onClick={() => setTagDraft({ id: tag.id, name: tag.name, color: tag.colorHex })}
                    aria-label={t('actions.edit')}
                  >
                    <Pencil size={15} />
                  </button>
                  <button
                    type="button"
                    className="tg-icon-button h-8 w-8 hover:text-priority-urgent"
                    onClick={() => setTagToDelete(tag)}
                    aria-label={t('actions.delete')}
                  >
                    <Trash2 size={15} />
                  </button>
                </div>
              ))}

              <div className="rounded-tg border border-line p-2">
                <input
                  className="tg-input mb-2"
                  value={tagDraft.name}
                  onChange={(event) => setTagDraft((draft) => ({ ...draft, name: event.target.value }))}
                  placeholder={t('settings.tagName')}
                  maxLength={60}
                />
                <div className="flex items-center justify-between gap-2">
                  <div className="flex flex-wrap gap-1.5">
                    {TAG_COLORS.map((color) => (
                      <button
                        key={color}
                        type="button"
                        onClick={() => setTagDraft((draft) => ({ ...draft, color }))}
                        className={cn(
                          'h-6 w-6 rounded-full transition active:scale-98',
                          color === tagDraft.color && 'ring-2 ring-accent ring-offset-2 ring-offset-panel',
                        )}
                        style={{ backgroundColor: color }}
                        aria-label={color}
                      />
                    ))}
                  </div>
                  <button type="button" className="tg-button px-3 py-1.5 text-sm" onClick={() => void submitTag()}>
                    {tagDraft.id ? <Check size={16} /> : t('actions.add')}
                  </button>
                </div>
                {tagError && <p className="mt-2 text-sm text-priority-urgent">{tagError}</p>}
              </div>
            </div>
          </Section>

          <Section title={t('settings.security')}>
            <div className="flex flex-col gap-2">
              <input
                className="tg-input"
                type="password"
                inputMode="numeric"
                autoComplete="off"
                value={pinForm.current}
                onChange={(event) => setPinForm((form) => ({ ...form, current: event.target.value }))}
                placeholder={t('auth.currentPin')}
                maxLength={6}
              />
              <input
                className="tg-input"
                type="password"
                inputMode="numeric"
                autoComplete="off"
                value={pinForm.next}
                onChange={(event) => setPinForm((form) => ({ ...form, next: event.target.value }))}
                placeholder={t('auth.newPin')}
                maxLength={6}
              />
              <button type="button" className="tg-button" onClick={() => void submitPin()}>
                {t('auth.changePin')}
              </button>
              {pinMessage && (
                <p className={cn('text-sm', pinMessage.type === 'ok' ? 'text-priority-low' : 'text-priority-urgent')}>
                  {pinMessage.text}
                </p>
              )}

              <button
                type="button"
                className="tg-button-ghost mt-1 justify-start px-0 text-priority-urgent"
                onClick={() => {
                  setOpen(false);
                  signOut();
                }}
              >
                <LogOut size={16} />
                {t('auth.signOut')}
              </button>
            </div>
          </Section>

          <p className="pb-2 text-center text-xs text-muted">{t('settings.version', { version: APP_VERSION })}</p>
        </div>
      </Drawer>

      <ConfirmDialog
        open={Boolean(tagToDelete)}
        title={t('confirm.deleteTagTitle')}
        body={t('confirm.deleteTagBody', { name: tagToDelete?.name ?? '' })}
        confirmLabel={t('actions.delete')}
        onCancel={() => setTagToDelete(null)}
        onConfirm={() => {
          if (tagToDelete) deleteTag.mutate(tagToDelete.id);
          setTagToDelete(null);
        }}
      />
    </>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section>
      <h3 className="mb-2 text-xs font-medium uppercase tracking-wide text-muted">{title}</h3>
      {children}
    </section>
  );
}

function Choice({ active, label, onClick }: { active: boolean; label: string; onClick: () => void }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        'rounded-tg border px-3 py-1.5 text-sm transition active:scale-98',
        active ? 'border-transparent bg-accent text-white' : 'border-line text-ink hover:bg-hover',
      )}
    >
      {label}
    </button>
  );
}

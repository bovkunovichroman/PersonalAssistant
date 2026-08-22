import { useEffect, useState, type ReactNode } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { useQueryClient } from '@tanstack/react-query';
import { Check, LogOut, Pencil, Trash2, Unlink } from 'lucide-react';
import { ConfirmDialog } from '@/components/ui/ConfirmDialog';
import { Drawer } from '@/components/ui/Drawer';
import { Spinner } from '@/components/ui/Spinner';
import { authApi } from '@/api/endpoints';
import { useCreateTag, useDeleteTag, useTagsQuery, useUpdateTag } from '@/hooks/useTags';
import { SETTINGS_KEY, useSettingsQuery, useUpdateSettings } from '@/hooks/useSettings';
import {
  useSendTelegramTest,
  useSetTelegramBotToken,
  useStartTelegramLink,
  useTelegramLinkStatus,
  useUnlinkTelegram,
} from '@/hooks/useTelegram';
import { persistLanguage } from '@/i18n';
import { cn, contrastText } from '@/lib/utils';
import { useAuthStore } from '@/store/authStore';
import { useUiStore } from '@/store/uiStore';
import { REMINDER_OFFSET_OPTIONS, type Language, type Tag, type Theme } from '@/types';

const AUTO_LOCK_OPTIONS = [0, 5, 15, 30, 60];
const TAG_COLORS = ['#5288c1', '#43a047', '#fb8c00', '#e53935', '#8e24aa', '#00897b', '#f06292', '#607d8b'];
const APP_VERSION = '1.0.0';

export function SettingsSheet() {
  const { t, i18n } = useTranslation();
  const queryClient = useQueryClient();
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

  const [botToken, setBotToken] = useState('');
  const [botTokenError, setBotTokenError] = useState<string | null>(null);
  const [linking, setLinking] = useState(false);
  const [testMessage, setTestMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null);

  const setBotTokenMutation = useSetTelegramBotToken();
  const startLink = useStartTelegramLink();
  const linkStatus = useTelegramLinkStatus(open && linking);
  const unlinkTelegram = useUnlinkTelegram();
  const sendTest = useSendTelegramTest();

  const reminderOffsets = settings?.telegramReminderOffsetsMinutes ?? [];

  useEffect(() => {
    if (linkStatus.data?.linked) {
      setLinking(false);
      // The link status query is separate from the settings cache the "connected" UI
      // reads from, so confirming the link must explicitly refresh settings too.
      void queryClient.invalidateQueries({ queryKey: SETTINGS_KEY });
    }
  }, [linkStatus.data?.linked, queryClient]);

  const submitBotToken = async () => {
    setBotTokenError(null);
    try {
      await setBotTokenMutation.mutateAsync(botToken.trim());
      setBotToken('');
    } catch {
      setBotTokenError(t('settings.telegram.tokenInvalid'));
    }
  };

  const beginLink = async () => {
    setLinking(true);
    try {
      await startLink.mutateAsync();
    } catch {
      setLinking(false);
    }
  };

  const toggleOffset = (minutes: number) => {
    const next = reminderOffsets.includes(minutes)
      ? reminderOffsets.filter((m) => m !== minutes)
      : [...reminderOffsets, minutes];
    updateSettings.mutate({ telegramReminderOffsetsMinutes: next });
  };

  const runTest = async () => {
    setTestMessage(null);
    try {
      await sendTest.mutateAsync();
      setTestMessage({ type: 'ok', text: t('settings.telegram.testSent') });
    } catch {
      setTestMessage({ type: 'error', text: t('settings.telegram.testFailed') });
    }
  };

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

          <Section title={t('settings.telegram.title')}>
            <div className="flex flex-col gap-3">
              {!settings?.telegramBotConfigured && (
                <div className="rounded-tg border border-line p-3">
                  <p className="mb-2 text-sm text-muted">{t('settings.telegram.tokenHint')}</p>
                  <input
                    className="tg-input mb-2"
                    value={botToken}
                    onChange={(event) => setBotToken(event.target.value)}
                    placeholder={t('settings.telegram.tokenPlaceholder')}
                    autoComplete="off"
                  />
                  <button
                    type="button"
                    className="tg-button"
                    disabled={!botToken.trim() || setBotTokenMutation.isPending}
                    onClick={() => void submitBotToken()}
                  >
                    {t('settings.telegram.saveToken')}
                  </button>
                  {botTokenError && <p className="mt-2 text-sm text-priority-urgent">{botTokenError}</p>}
                </div>
              )}

              {settings?.telegramBotConfigured && !settings.telegramChatLinked && (
                <div className="rounded-tg border border-line p-3">
                  {!linking ? (
                    <>
                      <p className="mb-2 text-sm text-muted">
                        {t('settings.telegram.linkHint', { bot: settings.telegramBotUsername ?? '' })}
                      </p>
                      <button
                        type="button"
                        className="tg-button"
                        disabled={startLink.isPending}
                        onClick={() => void beginLink()}
                      >
                        {t('settings.telegram.connect')}
                      </button>
                    </>
                  ) : (
                    <div className="flex flex-col items-center gap-2 py-1 text-center">
                      <p className="text-sm text-muted">{t('settings.telegram.enterCode')}</p>
                      <p className="text-2xl font-bold tracking-[0.3em] text-ink">{startLink.data?.code}</p>
                      {/* The start payload makes Telegram send "/start <code>" on tap,
                          so the code above is only needed if the deep link is blocked. */}
                      <a
                        className="text-sm text-accent"
                        href={
                          startLink.data?.code
                            ? `https://t.me/${settings.telegramBotUsername}?start=${startLink.data.code}`
                            : `https://t.me/${settings.telegramBotUsername}`
                        }
                        target="_blank"
                        rel="noreferrer"
                      >
                        @{settings.telegramBotUsername}
                      </a>
                      <p className="mt-1 flex items-center gap-1.5 text-xs text-muted">
                        <Spinner className="h-3 w-3" /> {t('settings.telegram.waiting')}
                      </p>
                    </div>
                  )}
                </div>
              )}

              {settings?.telegramChatLinked && (
                <>
                  <div className="flex items-center justify-between rounded-tg border border-line px-3 py-2">
                    <span className="text-sm text-ink">
                      {t('settings.telegram.connectedAs', { bot: settings.telegramBotUsername ?? '' })}
                    </span>
                    <button
                      type="button"
                      className="tg-icon-button h-8 w-8"
                      onClick={() => unlinkTelegram.mutate()}
                      aria-label={t('settings.telegram.disconnect')}
                    >
                      <Unlink size={15} />
                    </button>
                  </div>

                  <p className="text-sm text-muted">
                    <Trans
                      i18nKey="settings.telegram.botMenuHint"
                      components={{
                        botLink: (
                          <a
                            className="text-accent"
                            href={`https://t.me/${settings.telegramBotUsername}`}
                            target="_blank"
                            rel="noreferrer"
                          />
                        ),
                      }}
                    />
                  </p>

                  <div className="flex gap-2">
                    <Choice
                      active={settings.telegramNotificationsEnabled}
                      label={t('settings.telegram.on')}
                      onClick={() => updateSettings.mutate({ telegramNotificationsEnabled: true })}
                    />
                    <Choice
                      active={!settings.telegramNotificationsEnabled}
                      label={t('settings.telegram.off')}
                      onClick={() => updateSettings.mutate({ telegramNotificationsEnabled: false })}
                    />
                  </div>

                  {settings.telegramNotificationsEnabled && (
                    <div className="flex flex-wrap gap-2">
                      {REMINDER_OFFSET_OPTIONS.map((minutes) => (
                        <Choice
                          key={minutes}
                          active={reminderOffsets.includes(minutes)}
                          label={
                            minutes === 0
                              ? t('settings.telegram.offsetDue')
                              : t('settings.autoLockMinutes', { count: minutes })
                          }
                          onClick={() => toggleOffset(minutes)}
                        />
                      ))}
                    </div>
                  )}

                  <button
                    type="button"
                    className="tg-button-ghost justify-start px-0"
                    onClick={() => void runTest()}
                    disabled={sendTest.isPending}
                  >
                    {t('settings.telegram.sendTest')}
                  </button>
                  {testMessage && (
                    <p className={cn('text-sm', testMessage.type === 'ok' ? 'text-priority-low' : 'text-priority-urgent')}>
                      {testMessage.text}
                    </p>
                  )}
                </>
              )}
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

import { useEffect } from 'react';
import { useUpdateSettings } from './useSettings';
import type { Settings } from '@/types';

function browserTimeZone(): string | null {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || null;
  } catch {
    return null;
  }
}

/**
 * Keeps the server's copy of the time zone in step with the browser.
 *
 * The web client sends its UTC offset with every task query, but the Telegram bot
 * has no browser to ask - it formats due dates from this stored IANA id instead.
 */
export function useTimeZoneSync(settings: Settings | undefined) {
  const updateSettings = useUpdateSettings();
  const mutate = updateSettings.mutate;

  useEffect(() => {
    if (!settings) return;

    const zone = browserTimeZone();
    if (!zone || zone === settings.timeZoneId) return;

    mutate({ timeZoneId: zone });
  }, [settings, mutate]);
}

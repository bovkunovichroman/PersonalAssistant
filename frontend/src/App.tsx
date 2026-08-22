import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { setUnauthorizedHandler } from '@/api/client';
import { authApi } from '@/api/endpoints';
import { PinLock } from '@/components/auth/PinLock';
import { AppShell } from '@/components/layout/AppShell';
import { Spinner } from '@/components/ui/Spinner';
import { useAutoLock } from '@/hooks/useAutoLock';
import { useSettingsQuery } from '@/hooks/useSettings';
import { useTheme } from '@/hooks/useTheme';
import { useTimeZoneSync } from '@/hooks/useTimeZoneSync';
import { persistLanguage } from '@/i18n';
import { useAuthStore } from '@/store/authStore';
import { useUiStore } from '@/store/uiStore';
import type { AuthResponse } from '@/types';

export default function App() {
  useTheme();

  const { i18n } = useTranslation();
  const token = useAuthStore((state) => state.token);
  const isLocked = useAuthStore((state) => state.isLocked);
  const signIn = useAuthStore((state) => state.signIn);
  const signOut = useAuthStore((state) => state.signOut);
  const lock = useAuthStore((state) => state.lock);
  const setTheme = useUiStore((state) => state.setTheme);

  const authenticated = Boolean(token) && !isLocked;

  const statusQuery = useQuery({
    queryKey: ['auth-status'],
    queryFn: () => authApi.status(),
    staleTime: Infinity,
    retry: 1,
  });

  const settingsQuery = useSettingsQuery(authenticated);
  const settings = settingsQuery.data;

  // A rejected token drops the session instead of leaving the UI stuck on errors.
  useEffect(() => {
    setUnauthorizedHandler(() => signOut());
    return () => setUnauthorizedHandler(null);
  }, [signOut]);

  // Server-side preferences win once they arrive.
  useEffect(() => {
    if (!settings) return;

    setTheme(settings.theme);

    if (settings.language !== i18n.language) {
      void i18n.changeLanguage(settings.language);
      persistLanguage(settings.language);
    }
  }, [settings, setTheme, i18n]);

  useAutoLock(settings?.autoLockMinutes ?? 15, lock, authenticated);
  useTimeZoneSync(settings);

  const onAuthenticated = (response: AuthResponse) => {
    signIn(response.token, response.expiresAt);
    setTheme(response.settings.theme);

    if (response.settings.language !== i18n.language) {
      void i18n.changeLanguage(response.settings.language);
      persistLanguage(response.settings.language);
    }

    void statusQuery.refetch();
  };

  if (statusQuery.isLoading) {
    return (
      <div className="flex h-[100dvh] items-center justify-center bg-app text-accent">
        <Spinner className="h-7 w-7" />
      </div>
    );
  }

  if (statusQuery.data && !statusQuery.data.isConfigured) {
    return <PinLock mode="setup" onAuthenticated={onAuthenticated} />;
  }

  if (!token) {
    return <PinLock mode="login" onAuthenticated={onAuthenticated} />;
  }

  if (isLocked) {
    return <PinLock mode="locked" onAuthenticated={onAuthenticated} />;
  }

  return <AppShell />;
}

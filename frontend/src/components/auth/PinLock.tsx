import { useCallback, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Check, Delete, Globe, ListChecks } from 'lucide-react';
import { ApiError } from '@/api/client';
import { authApi } from '@/api/endpoints';
import { persistLanguage } from '@/i18n';
import { haptic } from '@/lib/haptics';
import { cn } from '@/lib/utils';
import { useAuthStore } from '@/store/authStore';
import type { AuthResponse, Language } from '@/types';

const MIN_LENGTH = 4;
const MAX_LENGTH = 6;

type PinMode = 'setup' | 'login' | 'locked';

interface PinLockProps {
  mode: PinMode;
  onAuthenticated: (response: AuthResponse) => void;
}

export function PinLock({ mode, onAuthenticated }: PinLockProps) {
  const { t, i18n } = useTranslation();
  const signOut = useAuthStore((state) => state.signOut);

  const [pin, setPin] = useState('');
  const [firstPin, setFirstPin] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [shake, setShake] = useState(false);
  const [busy, setBusy] = useState(false);

  const isConfirmStep = mode === 'setup' && firstPin !== null;

  const title = isConfirmStep
    ? t('auth.confirmTitle')
    : mode === 'setup'
      ? t('auth.setupTitle')
      : mode === 'locked'
        ? t('auth.lockedTitle')
        : t('auth.loginTitle');

  const subtitle = isConfirmStep
    ? t('auth.confirmSubtitle')
    : mode === 'setup'
      ? t('auth.setupSubtitle')
      : mode === 'locked'
        ? t('auth.lockedSubtitle')
        : t('auth.loginSubtitle');

  const fail = useCallback((message: string) => {
    setError(message);
    setShake(true);
    setPin('');
    haptic('error');
    window.setTimeout(() => setShake(false), 420);
  }, []);

  const submit = useCallback(async () => {
    if (pin.length < MIN_LENGTH || busy) return;

    setBusy(true);
    setError(null);

    try {
      if (mode === 'setup') {
        if (firstPin === null) {
          setFirstPin(pin);
          setPin('');
          haptic('light');
          return;
        }

        if (firstPin !== pin) {
          setFirstPin(null);
          fail(t('auth.mismatch'));
          return;
        }

        onAuthenticated(await authApi.setup(pin));
        return;
      }

      onAuthenticated(await authApi.login(pin));
    } catch (caught) {
      if (caught instanceof ApiError && caught.status === 429) {
        fail(t('auth.tooManyAttempts', { seconds: caught.retryAfterSeconds ?? 300 }));
      } else if (caught instanceof ApiError && (caught.status === 401 || caught.status === 404)) {
        fail(t('auth.invalidPin'));
      } else {
        fail(t('errors.network'));
      }
    } finally {
      setBusy(false);
    }
  }, [busy, fail, firstPin, mode, onAuthenticated, pin, t]);

  const press = useCallback(
    (digit: string) => {
      setError(null);
      haptic('light');
      setPin((current) => (current.length >= MAX_LENGTH ? current : current + digit));
    },
    [],
  );

  const backspace = useCallback(() => {
    haptic('light');
    setPin((current) => current.slice(0, -1));
  }, []);

  // Physical keyboard support on desktop.
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (/^\d$/.test(event.key)) {
        press(event.key);
      } else if (event.key === 'Backspace') {
        backspace();
      } else if (event.key === 'Enter') {
        void submit();
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [backspace, press, submit]);

  const toggleLanguage = () => {
    const next: Language = i18n.language === 'ru' ? 'en' : 'ru';
    void i18n.changeLanguage(next);
    persistLanguage(next);
  };

  return (
    <div className="safe-top safe-bottom flex min-h-[100dvh] flex-col items-center justify-center bg-app px-6">
      <button
        type="button"
        onClick={toggleLanguage}
        className="tg-button-ghost absolute right-4 top-[calc(env(safe-area-inset-top,0px)+12px)] text-sm text-muted"
      >
        <Globe size={16} />
        {i18n.language === 'ru' ? 'RU' : 'EN'}
      </button>

      <div className="mb-8 flex h-16 w-16 items-center justify-center rounded-full bg-accent text-white">
        <ListChecks size={30} />
      </div>

      <h1 className="text-xl font-semibold text-ink">{title}</h1>
      <p className="mt-1 max-w-xs text-center text-sm text-muted">{subtitle}</p>

      <div className={cn('mt-8 flex h-6 items-center gap-3', shake && 'animate-shake')}>
        {Array.from({ length: MAX_LENGTH }).map((_, index) => (
          <span
            key={index}
            className={cn(
              'h-3 w-3 rounded-full transition-all duration-150',
              index < pin.length ? 'scale-110 bg-accent' : 'bg-muted/30',
            )}
          />
        ))}
      </div>

      <p className="mt-3 h-5 text-sm text-priority-urgent">{error ?? ''}</p>

      <div className="mt-4 grid w-full max-w-[280px] grid-cols-3 gap-3">
        {['1', '2', '3', '4', '5', '6', '7', '8', '9'].map((digit) => (
          <PinKey key={digit} onClick={() => press(digit)} label={digit} />
        ))}

        <button
          type="button"
          onClick={backspace}
          className="flex h-[68px] items-center justify-center rounded-full text-muted transition active:scale-98 hover:bg-hover"
          aria-label="backspace"
        >
          <Delete size={22} />
        </button>

        <PinKey onClick={() => press('0')} label="0" />

        <button
          type="button"
          onClick={() => void submit()}
          disabled={pin.length < MIN_LENGTH || busy}
          className={cn(
            'flex h-[68px] items-center justify-center rounded-full transition active:scale-98',
            pin.length >= MIN_LENGTH && !busy
              ? 'bg-accent text-white hover:bg-accent-hover'
              : 'text-muted/40',
          )}
          aria-label={t('auth.submit')}
        >
          <Check size={24} />
        </button>
      </div>

      {mode === 'locked' && (
        <button type="button" onClick={signOut} className="mt-8 text-sm text-muted hover:text-ink">
          {t('auth.signOut')}
        </button>
      )}
    </div>
  );
}

function PinKey({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className="flex h-[68px] items-center justify-center rounded-full bg-panel text-2xl font-medium text-ink
                 transition active:scale-98 hover:bg-hover"
    >
      {label}
    </button>
  );
}

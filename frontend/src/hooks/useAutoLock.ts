import { useEffect, useRef } from 'react';

const ACTIVITY_EVENTS = ['pointerdown', 'keydown', 'touchstart', 'wheel'] as const;

/**
 * Locks the session after a period of inactivity. The last-activity timestamp is
 * also checked when the tab becomes visible again, so a PWA that was pushed to the
 * background (where timers are throttled) still locks on return.
 */
export function useAutoLock(minutes: number, onLock: () => void, active: boolean): void {
  const lastActivity = useRef(Date.now());
  const callback = useRef(onLock);
  callback.current = onLock;

  useEffect(() => {
    if (!active || minutes <= 0) {
      return;
    }

    const timeoutMs = minutes * 60_000;
    const touch = () => {
      lastActivity.current = Date.now();
    };

    const check = () => {
      if (Date.now() - lastActivity.current >= timeoutMs) {
        callback.current();
      }
    };

    const onVisibility = () => {
      if (document.visibilityState === 'visible') {
        check();
      } else {
        touch();
      }
    };

    ACTIVITY_EVENTS.forEach((event) => window.addEventListener(event, touch, { passive: true }));
    document.addEventListener('visibilitychange', onVisibility);

    const interval = window.setInterval(check, 15_000);
    touch();

    return () => {
      ACTIVITY_EVENTS.forEach((event) => window.removeEventListener(event, touch));
      document.removeEventListener('visibilitychange', onVisibility);
      window.clearInterval(interval);
    };
  }, [minutes, active]);
}

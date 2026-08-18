import { useEffect } from 'react';
import { useUiStore } from '@/store/uiStore';

const THEME_COLORS = {
  dark: '#0e1621',
  light: '#f4f4f5',
} as const;

/** Keeps the <html> class and the iOS status-bar colour in sync with the chosen theme. */
export function useTheme(): void {
  const theme = useUiStore((state) => state.theme);

  useEffect(() => {
    const root = document.documentElement;
    root.classList.toggle('dark', theme === 'dark');
    root.style.colorScheme = theme;

    const meta = document.querySelector('meta[name="theme-color"]');
    meta?.setAttribute('content', THEME_COLORS[theme]);
  }, [theme]);
}

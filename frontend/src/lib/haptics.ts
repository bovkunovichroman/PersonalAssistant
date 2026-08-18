type HapticKind = 'light' | 'medium' | 'error';

const PATTERNS: Record<HapticKind, number | number[]> = {
  light: 8,
  medium: 18,
  error: [0, 40, 60, 40],
};

/**
 * Tiny vibration feedback. iOS Safari ignores navigator.vibrate, so the UI never
 * depends on it — the CSS press/shake animations carry the feedback there.
 */
export function haptic(kind: HapticKind = 'light'): void {
  try {
    navigator.vibrate?.(PATTERNS[kind]);
  } catch {
    // ignored
  }
}

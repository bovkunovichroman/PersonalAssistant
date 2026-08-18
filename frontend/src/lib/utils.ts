import { addDays, format, isPast, isToday, isTomorrow, startOfDay } from 'date-fns';
import { enUS, ru } from 'date-fns/locale';
import type { Language, TaskPriority } from '@/types';

export function cn(...classes: Array<string | false | null | undefined>): string {
  return classes.filter(Boolean).join(' ');
}

export const priorityColor: Record<TaskPriority, string> = {
  Low: '#43a047',
  Medium: '#fdd835',
  High: '#fb8c00',
  Urgent: '#e53935',
};

export function localeOf(language: Language) {
  return language === 'ru' ? ru : enUS;
}

export interface DueDateInfo {
  label: string;
  isOverdue: boolean;
  isToday: boolean;
}

/**
 * Human-friendly due date: "Today 18:00", "Tomorrow", "12 Sep", "12 Sep 2027".
 * `labels` carries the already-translated "today"/"tomorrow" words.
 */
export function describeDueDate(
  value: string,
  language: Language,
  labels: { today: string; tomorrow: string; at: string },
): DueDateInfo {
  const date = new Date(value);
  const locale = localeOf(language);
  const hasTime = date.getHours() !== 0 || date.getMinutes() !== 0;
  const time = hasTime ? format(date, 'HH:mm') : '';

  if (isToday(date)) {
    return {
      label: hasTime ? `${labels.today} ${labels.at} ${time}` : labels.today,
      isOverdue: isPast(date) && hasTime,
      isToday: true,
    };
  }

  if (isTomorrow(date)) {
    return { label: hasTime ? `${labels.tomorrow} ${labels.at} ${time}` : labels.tomorrow, isOverdue: false, isToday: false };
  }

  const sameYear = date.getFullYear() === new Date().getFullYear();
  const pattern = sameYear ? 'd MMM' : 'd MMM yyyy';
  const datePart = format(date, pattern, { locale });

  return {
    label: hasTime ? `${datePart}, ${time}` : datePart,
    isOverdue: isPast(startOfDay(addDays(date, 1))),
    isToday: false,
  };
}

/** Presets used by the task editor: today 18:00, tomorrow 09:00, next Monday 09:00. */
export function datePreset(kind: 'today' | 'tomorrow' | 'nextWeek'): Date {
  const base = new Date();

  if (kind === 'today') {
    base.setHours(18, 0, 0, 0);
    return base;
  }

  if (kind === 'tomorrow') {
    const tomorrow = addDays(base, 1);
    tomorrow.setHours(9, 0, 0, 0);
    return tomorrow;
  }

  const daysUntilMonday = ((8 - base.getDay()) % 7) || 7;
  const nextMonday = addDays(base, daysUntilMonday);
  nextMonday.setHours(9, 0, 0, 0);
  return nextMonday;
}

/** <input type="datetime-local"> needs a local-time string without a timezone suffix. */
export function toDateTimeLocalValue(value: string | null): string {
  if (!value) return '';
  const date = new Date(value);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(
    date.getMinutes(),
  )}`;
}

export function fromDateTimeLocalValue(value: string): string | null {
  if (!value) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
}

/** Strips Markdown syntax so list rows show a clean one-line preview. */
export function markdownToPlainText(markdown: string): string {
  return markdown
    .replace(/```[\s\S]*?```/g, ' ')
    .replace(/`([^`]+)`/g, '$1')
    .replace(/!\[[^\]]*\]\([^)]*\)/g, ' ')
    .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1')
    .replace(/^\s{0,3}#{1,6}\s+/gm, '')
    .replace(/^\s*>\s?/gm, '')
    .replace(/^\s*[-*+]\s+(\[[ xX]\]\s*)?/gm, '• ')
    .replace(/^\s*\d+\.\s+/gm, '')
    .replace(/(\*\*|__)(.*?)\1/g, '$2')
    .replace(/(\*|_)(.*?)\1/g, '$2')
    .replace(/~~(.*?)~~/g, '$1')
    .replace(/\s+/g, ' ')
    .trim();
}

/** Readable text colour for a coloured tag chip. */
export function contrastText(hex: string): string {
  const normalized = hex.replace('#', '');
  const full =
    normalized.length === 3
      ? normalized
          .split('')
          .map((c) => c + c)
          .join('')
      : normalized;

  const r = Number.parseInt(full.slice(0, 2), 16);
  const g = Number.parseInt(full.slice(2, 4), 16);
  const b = Number.parseInt(full.slice(4, 6), 16);

  if ([r, g, b].some(Number.isNaN)) return '#ffffff';

  const luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
  return luminance > 0.6 ? '#101010' : '#ffffff';
}

export function debounce<T extends (...args: never[]) => void>(fn: T, ms: number): T & { cancel: () => void } {
  let timer: ReturnType<typeof setTimeout> | undefined;

  const wrapped = ((...args: Parameters<T>) => {
    if (timer) clearTimeout(timer);
    timer = setTimeout(() => fn(...(args as never[])), ms);
  }) as T & { cancel: () => void };

  wrapped.cancel = () => {
    if (timer) clearTimeout(timer);
  };

  return wrapped;
}

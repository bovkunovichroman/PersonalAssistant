import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

interface SegmentedProps<T extends string> {
  value: T;
  options: Array<{ value: T; label: string; icon?: ReactNode }>;
  onChange: (value: T) => void;
  className?: string;
}

export function Segmented<T extends string>({ value, options, onChange, className }: SegmentedProps<T>) {
  return (
    <div className={cn('inline-flex rounded-tg bg-hover p-0.5', className)}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          onClick={() => onChange(option.value)}
          className={cn(
            'inline-flex items-center gap-1.5 rounded-[8px] px-3 py-1.5 text-sm font-medium transition active:scale-98',
            option.value === value ? 'bg-accent text-white shadow-sm' : 'text-muted hover:text-ink',
          )}
          aria-pressed={option.value === value}
        >
          {option.icon}
          {option.label}
        </button>
      ))}
    </div>
  );
}

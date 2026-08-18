import { useEffect, type ReactNode } from 'react';
import { X } from 'lucide-react';
import { cn } from '@/lib/utils';

interface DrawerProps {
  open: boolean;
  onClose: () => void;
  title?: string;
  children: ReactNode;
  footer?: ReactNode;
  /** Renders as a compact centered dialog instead of a tall sheet. */
  compact?: boolean;
}

/**
 * Bottom sheet on phones (Telegram-style slide-up), centered dialog from `sm` up.
 */
export function Drawer({ open, onClose, title, children, footer, compact }: DrawerProps) {
  useEffect(() => {
    if (!open) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose();
    };

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    document.addEventListener('keydown', onKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener('keydown', onKeyDown);
    };
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-end justify-center sm:items-center">
      <div
        className="absolute inset-0 animate-fade-in bg-black/50 backdrop-blur-[2px]"
        onClick={onClose}
        aria-hidden="true"
      />

      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        className={cn(
          'relative flex w-full flex-col border border-line bg-panel shadow-2xl',
          'animate-slide-up rounded-t-2xl sm:animate-scale-in sm:rounded-tg',
          compact ? 'sm:max-w-sm' : 'sm:max-w-lg',
          'max-h-[92dvh] sm:max-h-[85dvh]',
        )}
      >
        {/* grab handle, phones only */}
        <div className="flex justify-center pt-2 sm:hidden">
          <span className="h-1 w-10 rounded-full bg-muted/40" />
        </div>

        {title && (
          <header className="flex items-center justify-between gap-3 px-4 py-3">
            <h2 className="text-lg font-semibold text-ink">{title}</h2>
            <button type="button" className="tg-icon-button" onClick={onClose} aria-label="Close">
              <X size={20} />
            </button>
          </header>
        )}

        <div className="min-h-0 flex-1 overflow-y-auto px-4 pb-4">{children}</div>

        {footer && (
          <footer className="safe-bottom border-t border-line bg-panel px-4 py-3">{footer}</footer>
        )}
      </div>
    </div>
  );
}

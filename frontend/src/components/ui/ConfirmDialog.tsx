import { useTranslation } from 'react-i18next';
import { Drawer } from './Drawer';

interface ConfirmDialogProps {
  open: boolean;
  title: string;
  body?: string;
  confirmLabel?: string;
  destructive?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}

export function ConfirmDialog({
  open,
  title,
  body,
  confirmLabel,
  destructive = true,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  const { t } = useTranslation();

  return (
    <Drawer open={open} onClose={onCancel} title={title} compact>
      {body && <p className="pb-2 pt-1 text-sm text-muted">{body}</p>}

      <div className="mt-4 flex gap-2">
        <button type="button" className="tg-button-ghost flex-1 border border-line" onClick={onCancel}>
          {t('actions.cancel')}
        </button>
        <button
          type="button"
          className="tg-button flex-1"
          style={destructive ? { backgroundColor: '#e53935' } : undefined}
          onClick={onConfirm}
        >
          {confirmLabel ?? t('actions.confirm')}
        </button>
      </div>
    </Drawer>
  );
}

import Modal from './Modal.jsx';

/**
 * Confirmation for destructive or irreversible actions (delete, cancel,
 * terminate, reverse). Mirrors the .note styling of the static mockup.
 */
export default function ConfirmDialog({
  open,
  title,
  message,
  confirmLabel,
  cancelLabel,
  onConfirm,
  onClose,
  labels,
  loading = false,
  danger = true,
}) {
  const t = labels.get;
  return (
    <Modal
      open={open}
      title={title}
      onClose={onClose}
      size="sm"
      loading={loading}
      footer={
        <>
          <button className="btn" onClick={onClose} type="button">
            {cancelLabel ?? t('Cancel', 'إلغاء')}
          </button>
          <button
            className={danger ? 'btn danger' : 'btn primary'}
            onClick={onConfirm}
            type="button"
            disabled={loading}
          >
            {confirmLabel ?? t('Confirm', 'تأكيد')}
          </button>
        </>
      }
    >
      <div className="note">{message}</div>
    </Modal>
  );
}

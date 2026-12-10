import { useEffect, useId, useRef } from 'react';

const SIZES = { sm: 380, md: 640, lg: 880, xl: 1120 };

export default function Modal({ open, title, onClose, children, footer, size = 'md', loading = false }) {
  const titleId = useId();
  const dialogRef = useRef(null);
  const onCloseRef = useRef(onClose);
  const loadingRef = useRef(loading);

  // Keep current callbacks and loading state without restarting the focus
  // lifecycle whenever a parent creates a new inline onClose function.
  useEffect(() => {
    onCloseRef.current = onClose;
    loadingRef.current = loading;
  });

  useEffect(() => {
    if (!open) return;
    const prevFocus = document.activeElement;
    const prevOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    const focusTimer = setTimeout(() => {
      const root = dialogRef.current;
      if (!root) return;
      const firstInput = root.querySelector('input, select, textarea, button:not([disabled])');
      if (firstInput) firstInput.focus();
      else root.focus();
    }, 0);

    const onKey = (e) => {
      if (e.key === 'Escape' && !loadingRef.current) onCloseRef.current?.();
    };
    document.addEventListener('keydown', onKey);
    return () => {
      clearTimeout(focusTimer);
      document.removeEventListener('keydown', onKey);
      document.body.style.overflow = prevOverflow;
      if (prevFocus && typeof prevFocus.focus === 'function') prevFocus.focus();
    };
  }, [open]);

  if (!open) return null;

  const width = SIZES[size] ?? SIZES.md;

  return (
    <div
      className="modal-bg show"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget && !loading) onClose?.();
      }}
    >
      <div
        ref={dialogRef}
        className="modal"
        style={{ width: `min(${width}px, 100%)` }}
        role="dialog"
        aria-modal="true"
        aria-labelledby={title ? titleId : undefined}
        tabIndex={-1}
      >
        {title && <h3 id={titleId}>{title}</h3>}
        <div style={{ pointerEvents: loading ? 'none' : 'auto', opacity: loading ? 0.55 : 1 }}>
          {children}
        </div>
        {footer && (
          <div style={{ display: 'flex', gap: 9, justifyContent: 'flex-end', marginTop: 18 }}>
            {footer}
          </div>
        )}
      </div>
    </div>
  );
}

/** Standard Cancel button used in almost every modal footer. */
export function CancelButton({ onClose, labels }) {
  const t = labels.get;
  return (
    <button className="btn" onClick={onClose} type="button">
      {t('Cancel', 'إلغاء')}
    </button>
  );
}

/** Standard primary submit button with a busy state. */
export function SaveButton({ labels, loading = false, children }) {
  const t = labels.get;
  return (
    <button className="btn primary" type="submit" disabled={loading}>
      {loading ? (children ?? t('Saving…', 'جارٍ الحفظ…')) : (children ?? t('Save', 'حفظ'))}
    </button>
  );
}

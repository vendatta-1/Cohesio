import React, { useEffect } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { dismissToast } from '../../features/ui/uiSlice';

const ICON_MAP = {
  success: 'bi-check-circle-fill text-success',
  danger: 'bi-exclamation-octagon-fill text-danger',
  warning: 'bi-exclamation-triangle-fill text-warning',
  info: 'bi-info-circle-fill text-primary',
};

export default function ToastStack() {
  const dispatch = useDispatch();
  const toasts = useSelector((state) => state.ui.toasts);

  useEffect(() => {
    if (toasts.length === 0) return undefined;
    const timers = toasts.map((t) =>
      setTimeout(() => dispatch(dismissToast(t.id)), t.variant === 'danger' ? 7000 : 4200)
    );
    return () => timers.forEach(clearTimeout);
  }, [toasts, dispatch]);

  if (toasts.length === 0) return null;

  return (
    <div className="coh-toast-stack">
      {toasts.map((toast) => (
        <div
          key={toast.id}
          className="bg-white border rounded-3 shadow-sm p-3 d-flex align-items-start gap-2"
          style={{ borderLeft: '4px solid var(--coh-accent)' }}
          role="status"
        >
          <i className={`bi ${ICON_MAP[toast.variant] || ICON_MAP.info} mt-1`} />
          <div className="flex-grow-1 small">
            {toast.title && <div className="fw-semibold text-dark">{toast.title}</div>}
            <div className="text-secondary">{toast.message}</div>
            {toast.correlationId && (
              <div className="text-muted font-mono mt-1" style={{ fontSize: '0.7rem' }}>
                cid: {toast.correlationId}
              </div>
            )}
          </div>
          <button
            type="button"
            className="btn-close btn-close-sm"
            style={{ fontSize: '0.65rem' }}
            aria-label="Close"
            onClick={() => dispatch(dismissToast(toast.id))}
          />
        </div>
      ))}
    </div>
  );
}

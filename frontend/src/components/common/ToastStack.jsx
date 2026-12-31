import React, { useEffect } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { dismissToast } from '../../features/ui/uiSlice';

const VARIANT_META = {
  success: { color: '#059669', icon: 'bi-check-circle-fill' },
  danger: { color: '#dc2626', icon: 'bi-x-circle-fill' },
  warning: { color: '#d97706', icon: 'bi-exclamation-triangle-fill' },
  info: { color: '#4338ca', icon: 'bi-info-circle-fill' },
};

function ToastItem({ toast, onDismiss }) {
  useEffect(() => {
    const timer = setTimeout(() => onDismiss(toast.id), 5000);
    return () => clearTimeout(timer);
  }, [toast.id, onDismiss]);

  const meta = VARIANT_META[toast.variant] || VARIANT_META.info;

  return (
    <div className="coh-toast-item coh-toast-in p-3 ps-4" role="status">
      <span className="coh-toast-stripe" style={{ background: meta.color }} />
      <div className="d-flex align-items-start gap-2">
        <i className={`bi ${meta.icon} mt-1`} style={{ color: meta.color }} />
        <div className="flex-grow-1 min-w-0">
          {toast.title && <div className="fw-semibold small text-dark">{toast.title}</div>}
          {toast.message && <div className="small text-secondary">{toast.message}</div>}
          {toast.correlationId && (
            <div className="font-mono text-muted mt-1" style={{ fontSize: '0.68rem' }}>
              Ref: {toast.correlationId}
            </div>
          )}
        </div>
        <button
          type="button"
          className="btn-close btn-sm"
          style={{ fontSize: '0.65rem' }}
          aria-label="Dismiss"
          onClick={() => onDismiss(toast.id)}
        />
      </div>
      <span className="coh-toast-bar" style={{ background: meta.color, opacity: 0.45 }} />
    </div>
  );
}

export default function ToastStack() {
  const dispatch = useDispatch();
  const toasts = useSelector((s) => s.ui.toasts);

  if (toasts.length === 0) return null;

  return (
    <div className="coh-toast-stack" aria-live="polite">
      {toasts.map((t) => (
        <ToastItem key={t.id} toast={t} onDismiss={(id) => dispatch(dismissToast(id))} />
      ))}
    </div>
  );
}

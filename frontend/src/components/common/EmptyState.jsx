import React from 'react';

export default function EmptyState({
  icon = 'bi-inbox',
  tone = 'indigo',
  title,
  description,
  actionLabel,
  onAction,
}) {
  return (
    <div className="coh-empty-state">
      <div className={`coh-module-badge ${tone} mx-auto mb-3`} style={{ width: 52, height: 52, fontSize: '1.45rem' }}>
        <i className={`bi ${icon}`} />
      </div>
      <h6 className="fw-bold mb-1">{title}</h6>
      {description && (
        <p className="small text-muted mx-auto mb-3" style={{ maxWidth: 420 }}>
          {description}
        </p>
      )}
      {actionLabel && onAction && (
        <button type="button" className="btn btn-primary btn-sm px-3" onClick={onAction}>
          <i className="bi bi-plus-lg me-1" />
          {actionLabel}
        </button>
      )}
    </div>
  );
}

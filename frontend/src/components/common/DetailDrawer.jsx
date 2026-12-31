import React, { useEffect } from 'react';

export default function DetailDrawer({ open, title, subtitle, onClose, children }) {
  useEffect(() => {
    if (!open) return undefined;
    const onKeyDown = (e) => {
      if (e.key === 'Escape') onClose?.();
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [open, onClose]);

  if (!open) return null;

  return (
    <>
      <div className="coh-backdrop coh-backdrop-fade" onClick={onClose} />
      <aside className="coh-drawer coh-drawer-slide" role="dialog" aria-label={title}>
        <div className="coh-drawer-header">
          <div className="min-w-0">
            <h6 className="fw-bold mb-0 text-truncate">{title}</h6>
            {subtitle && <div className="small text-muted mt-1 text-truncate">{subtitle}</div>}
          </div>
          <button type="button" className="btn-close flex-shrink-0" aria-label="Close" onClick={onClose} />
        </div>
        <div className="coh-drawer-body">{children}</div>
      </aside>
    </>
  );
}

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
      <div className="coh-backdrop" onClick={onClose} />
      <aside className="coh-drawer" role="dialog" aria-label={title}>
        <div className="coh-drawer-header">
          <div>
            <h6 className="fw-bold mb-0">{title}</h6>
            {subtitle && <div className="small text-muted mt-1">{subtitle}</div>}
          </div>
          <button type="button" className="btn-close" aria-label="Close" onClick={onClose} />
        </div>
        <div className="coh-drawer-body">{children}</div>
      </aside>
    </>
  );
}

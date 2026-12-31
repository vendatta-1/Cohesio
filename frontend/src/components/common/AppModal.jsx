import React, { useEffect } from 'react';

export default function AppModal({ open, title, subtitle, onClose, children, size = 'md' }) {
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
      <div className="modal d-block" tabIndex="-1" role="dialog" style={{ zIndex: 1055 }}>
        <div className={`modal-dialog modal-${size} modal-dialog-centered modal-dialog-scrollable`}>
          <div className="modal-content border-0 shadow-lg coh-modal-pop" style={{ borderRadius: 14 }}>
            <div className="modal-header border-bottom px-4 py-3">
              <div>
                <h6 className="modal-title fw-bold mb-0">{title}</h6>
                {subtitle && <div className="small text-muted mt-1">{subtitle}</div>}
              </div>
              <button type="button" className="btn-close" aria-label="Close" onClick={onClose} />
            </div>
            <div className="modal-body px-4 py-3">{children}</div>
          </div>
        </div>
      </div>
    </>
  );
}

import React, { useState } from 'react';
import AppModal from './AppModal';

export default function ConfirmModal({
  open,
  title,
  message,
  confirmLabel = 'Confirm',
  confirmVariant = 'danger',
  requireReason = false,
  onCancel,
  onConfirm,
}) {
  const [reason, setReason] = useState('');

  const handleConfirm = () => {
    onConfirm(reason.trim() || null);
    setReason('');
  };

  return (
    <AppModal open={open} title={title} onClose={onCancel} size="sm">
      <p className="small text-secondary mb-3">{message}</p>
      {requireReason && (
        <div className="mb-3">
          <label className="form-label small fw-semibold">Reason (audit log)</label>
          <textarea
            className="form-control form-control-sm"
            rows="2"
            placeholder="Optional reason recorded in audit metadata..."
            value={reason}
            onChange={(e) => setReason(e.target.value)}
          />
        </div>
      )}
      <div className="d-flex justify-content-end gap-2">
        <button type="button" className="btn btn-light border btn-sm" onClick={onCancel}>
          Cancel
        </button>
        <button type="button" className={`btn btn-${confirmVariant} btn-sm`} onClick={handleConfirm}>
          {confirmLabel}
        </button>
      </div>
    </AppModal>
  );
}

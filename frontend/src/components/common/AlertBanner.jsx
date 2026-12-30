import React from 'react';

export default function AlertBanner({ error, success, onDismiss }) {
  if (!error && !success) return null;

  if (success) {
    return (
      <div className="alert alert-success alert-dismissible fade show py-2" role="alert">
        <strong>Success:</strong> {success}
        {onDismiss && (
          <button type="button" className="btn-close" aria-label="Close" onClick={onDismiss} />
        )}
      </div>
    );
  }

  return (
    <div className="alert alert-danger alert-dismissible fade show py-2" role="alert">
      <div className="fw-semibold">
        [{error.code || `HTTP ${error.status}`}] {error.title}
      </div>
      <div className="small">{error.detail}</div>
      {error.correlationId && (
        <div className="small text-muted mt-1">
          Correlation ID: <code>{error.correlationId}</code>
        </div>
      )}
      {onDismiss && (
        <button type="button" className="btn-close" aria-label="Close" onClick={onDismiss} />
      )}
    </div>
  );
}

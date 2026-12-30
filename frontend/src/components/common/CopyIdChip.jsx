import React, { useState } from 'react';
import { shortId } from '../../utils/formatters';

export default function CopyIdChip({ value, full = false }) {
  const [copied, setCopied] = useState(false);

  if (!value) return <span className="text-muted">—</span>;

  const handleCopy = (e) => {
    e.stopPropagation();
    navigator.clipboard?.writeText(String(value));
    setCopied(true);
    setTimeout(() => setCopied(false), 1400);
  };

  return (
    <button
      type="button"
      className="coh-id-chip"
      title={`Click to copy: ${value}`}
      onClick={handleCopy}
    >
      <span>{full ? value : shortId(value)}</span>
      <i className={`bi ${copied ? 'bi-check2 text-success' : 'bi-copy opacity-75'}`} />
    </button>
  );
}

import React from 'react';
import { resolveStatusLabel } from '../../constants/iamConstants';

const VARIANT_MAP = {
  Active: 'coh-status-active',
  Pending: 'coh-status-pending',
  Suspended: 'coh-status-suspended',
  Locked: 'coh-status-suspended',
  Revoked: 'coh-status-suspended',
  Deactivated: 'coh-status-inactive',
  Inactive: 'coh-status-inactive',
  Expired: 'coh-status-inactive',
  Archived: 'coh-status-inactive',
};

export default function StatusPill({ status, kind = 'account', context = 'platform' }) {
  const label = resolveStatusLabel(status, kind, context);
  const cls = VARIANT_MAP[label] || 'coh-status-inactive';
  return (
    <span className={`coh-status-pill ${cls}`}>
      <span className="coh-status-dot" />
      {label}
    </span>
  );
}

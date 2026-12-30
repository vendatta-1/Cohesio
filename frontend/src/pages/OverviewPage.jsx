import React from 'react';
import { Link } from 'react-router-dom';
import { useSelector } from 'react-redux';
import { IDENTITY_CONTEXTS, resolveStatusLabel } from '../constants/iamConstants';
import { decodeJwtPayload, formatUtc } from '../utils/formatters';
import CopyIdChip from '../components/common/CopyIdChip';

export default function OverviewPage() {
  const { context, accessToken, actorId, contextId, expiresAtUtc, currentUser } = useSelector(
    (state) => state.auth
  );
  const { items: users, memberships } = useSelector((state) => state.users);
  const { items: roles, permissions } = useSelector((state) => state.roles);
  const { items: sessions } = useSelector((state) => state.sessions);

  const meta = IDENTITY_CONTEXTS[context];
  const claims = decodeJwtPayload(accessToken);
  const activeUsers = users.filter((u) => resolveStatusLabel(u.status, 'account', context) === 'Active').length;
  const suspendedUsers = users.filter((u) => resolveStatusLabel(u.status, 'account', context) === 'Suspended').length;

  const activeSessions = sessions.filter((s) => s.isActive).length;

  return (
    <div className="d-flex flex-column gap-4">
      {/* KPI Grid */}
      <div className="row g-3">
        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card">
            <div className="coh-kpi-label">{context === 'platform' ? 'Platform Operators' : 'Accounts'}</div>
            <div className="coh-kpi-value tabular-nums">{users.length}</div>
            <div className="small text-muted mt-1">
              <span className="text-success fw-medium">{activeUsers} active</span>
              {suspendedUsers > 0 && <span className="text-danger ms-2">{suspendedUsers} suspended</span>}
            </div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card">
            <div className="coh-kpi-label">Defined Roles</div>
            <div className="coh-kpi-value tabular-nums">{roles.length}</div>
            <div className="small text-muted mt-1">
              {permissions.length} registered permissions
            </div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card">
            <div className="coh-kpi-label">Active Sessions</div>
            <div className="coh-kpi-value tabular-nums">{activeSessions} / 5</div>
            <div className="small text-muted mt-1">Redis instant revocation enabled</div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card">
            <div className="coh-kpi-label">
              {context === 'platform' ? 'Auth Assurance' : 'Active Memberships'}
            </div>
            <div className="coh-kpi-value tabular-nums">
              {context === 'platform'
                ? currentUser?.mfaEnabled
                  ? 'AAL2 (MFA)'
                  : 'AAL1'
                : memberships.length}
            </div>
            <div className="small text-muted mt-1">
              {currentUser?.mfaEnabled ? 'TOTP MFA enrolled' : 'MFA optional — enroll in Security'}
            </div>
          </div>
        </div>
      </div>

      {/* Quick Actions + Current Token Claims */}
      <div className="row g-4">
        <div className="col-lg-5">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <span className="fw-semibold small">IAM Workflows</span>
              <span className="badge text-bg-light border text-secondary">{meta.label}</span>
            </div>
            <div className="p-3 d-flex flex-column gap-2">
              <Link
                to="/users"
                className="p-3 border rounded-3 text-decoration-none text-dark d-flex align-items-center justify-content-between"
              >
                <div className="d-flex align-items-center gap-3">
                  <i className="bi bi-person-plus fs-5 text-primary" />
                  <div>
                    <div className="fw-semibold small">Provision &amp; Manage Identities</div>
                    <div className="small text-muted">
                      Create credentials, manage memberships, and suspend/activate users.
                    </div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>

              <Link
                to="/roles"
                className="p-3 border rounded-3 text-decoration-none text-dark d-flex align-items-center justify-content-between"
              >
                <div className="d-flex align-items-center gap-3">
                  <i className="bi bi-sliders fs-5 text-success" />
                  <div>
                    <div className="fw-semibold small">Configure Roles &amp; Permission Matrix</div>
                    <div className="small text-muted">
                      Create custom least-privilege roles and toggle granular permissions live.
                    </div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>

              <Link
                to="/simulator"
                className="p-3 border rounded-3 text-decoration-none text-dark d-flex align-items-center justify-content-between"
              >
                <div className="d-flex align-items-center gap-3">
                  <i className="bi bi-cpu fs-5 text-warning" />
                  <div>
                    <div className="fw-semibold small">Test Effective Access (Policy Simulator)</div>
                    <div className="small text-muted">
                      Evaluate server-side ALLOW / DENY decisions across scopes and branches.
                    </div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>

              <Link
                to="/security"
                className="p-3 border rounded-3 text-decoration-none text-dark d-flex align-items-center justify-content-between"
              >
                <div className="d-flex align-items-center gap-3">
                  <i className="bi bi-shield-check fs-5 text-danger" />
                  <div>
                    <div className="fw-semibold small">Enroll TOTP MFA &amp; Manage Sessions</div>
                    <div className="small text-muted">
                      Enable 2FA, change password, or revoke active device sessions instantly.
                    </div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>
            </div>
          </div>
        </div>

        <div className="col-lg-7">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <span className="fw-semibold small">Active JWT Claims Inspector (Read-Only)</span>
              <span className="small text-muted">Expires: {formatUtc(expiresAtUtc)}</span>
            </div>
            <div className="p-3 small">
              <div className="row g-2 mb-3">
                <div className="col-sm-6">
                  <div className="text-muted" style={{ fontSize: '0.72rem' }}>ACTOR ID</div>
                  <CopyIdChip value={actorId} full />
                </div>
                <div className="col-sm-6">
                  <div className="text-muted" style={{ fontSize: '0.72rem' }}>CONTEXT BOUNDARY</div>
                  <div className="fw-medium">
                    {claims?.identity_context || context}{' '}
                    {contextId && <CopyIdChip value={contextId} />}
                  </div>
                </div>
              </div>

              <div className="text-muted mb-1" style={{ fontSize: '0.72rem' }}>DECODED PAYLOAD CLAIMS</div>
              <pre
                className="p-3 rounded-3 border bg-light font-mono mb-0"
                style={{ fontSize: '0.76rem', maxHeight: 270, overflow: 'auto' }}
              >
                {JSON.stringify(claims || {}, null, 2)}
              </pre>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

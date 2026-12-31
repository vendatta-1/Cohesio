import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useSelector } from 'react-redux';
import { IDENTITY_CONTEXTS, resolveStatusLabel } from '../constants/iamConstants';
import { iamApi } from '../api/iamApi';
import { decodeJwtPayload, formatUtc } from '../utils/formatters';
import CopyIdChip from '../components/common/CopyIdChip';

export default function OverviewPage() {
  const { context, accessToken, actorId, contextId, expiresAtUtc, currentUser, academyName } =
    useSelector((state) => state.auth);
  const { items: users, memberships } = useSelector((state) => state.users);
  const { items: roles, permissions } = useSelector((state) => state.roles);
  const { items: sessions } = useSelector((state) => state.sessions);
  const { courses, offerings, persons, myEnrollments } = useSelector((state) => state.lms);

  const [billingUsage, setBillingUsage] = useState(null);
  const [showClaims, setShowClaims] = useState(false);

  useEffect(() => {
    if (context === 'tenant') {
      iamApi
        .getTenantBillingUsage()
        .then((res) => setBillingUsage(res.data))
        .catch(() => setBillingUsage(null));
    } else {
      setBillingUsage(null);
    }
  }, [context]);

  const meta = IDENTITY_CONTEXTS[context];
  const claims = decodeJwtPayload(accessToken);
  const activeUsers = users.filter(
    (u) => resolveStatusLabel(u.status, 'account', context) === 'Active'
  ).length;
  const pendingUsers = users.filter(
    (u) => resolveStatusLabel(u.status, 'account', context) === 'Pending'
  ).length;
  const activeSessions = sessions.filter((s) => s.isActive).length;
  const publishedCourses = courses.filter((c) => c.status === 1).length;

  return (
    <div className="d-flex flex-column gap-4">
      {/* Welcome Hero Band */}
      <div className="coh-hero-band coh-page-enter">
        <div className="position-relative" style={{ zIndex: 1 }}>
          <div className="d-flex flex-wrap align-items-center justify-content-between gap-3">
            <div>
              <span
                className="badge rounded-pill mb-2"
                style={{ background: 'rgba(255,255,255,0.14)', color: '#e2e8f0' }}
              >
                {meta.label}
              </span>
              <h2 className="h4 fw-bold text-white mb-1 coh-display">
                Welcome back{currentUser?.displayName ? `, ${currentUser.displayName}` : ''}
              </h2>
              <p className="small mb-0" style={{ color: '#cbd5e1', maxWidth: 620 }}>
                {context === 'academy' && academyName
                  ? `Managing ${academyName} — courses, cohorts, enrollments, and access governance.`
                  : meta.tagline}
              </p>
            </div>
            <div className="d-flex flex-wrap gap-2">
              {context === 'academy' && (
                <>
                  <Link to="/learning" className="btn btn-teal btn-sm px-3">
                    <i className="bi bi-play-circle me-1" /> My Classroom
                  </Link>
                  <Link to="/catalog" className="btn btn-outline-light btn-sm px-3">
                    <i className="bi bi-journal-plus me-1" /> Course Studio
                  </Link>
                </>
              )}
              {context === 'tenant' && (
                <>
                  <Link to="/academies" className="btn btn-light btn-sm px-3 fw-semibold">
                    <i className="bi bi-building me-1" /> Academies
                  </Link>
                  <Link to="/billing" className="btn btn-outline-light btn-sm px-3">
                    <i className="bi bi-credit-card me-1" /> Quotas &amp; Billing
                  </Link>
                </>
              )}
              {context === 'platform' && (
                <>
                  <Link to="/academies" className="btn btn-light btn-sm px-3 fw-semibold">
                    <i className="bi bi-building me-1" /> Manage Tenants
                  </Link>
                  <Link to="/users" className="btn btn-outline-light btn-sm px-3">
                    <i className="bi bi-person-plus me-1" /> Operators
                  </Link>
                </>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* KPI Grid (Staggered Entrance) */}
      <div className="row g-3 coh-stagger">
        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card indigo">
            <div className="d-flex align-items-start justify-content-between">
              <div>
                <div className="coh-kpi-label">
                  {context === 'platform' ? 'Operators' : 'Accounts'}
                </div>
                <div className="coh-kpi-value tabular-nums">{users.length}</div>
              </div>
              <span className="coh-module-badge indigo">
                <i className="bi bi-people" />
              </span>
            </div>
            <div className="small text-muted mt-2">
              <span className="text-success fw-medium">{activeUsers} active</span>
              {pendingUsers > 0 && (
                <span className="text-warning ms-2">{pendingUsers} pending</span>
              )}
            </div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card violet">
            <div className="d-flex align-items-start justify-content-between">
              <div>
                <div className="coh-kpi-label">
                  {context === 'academy' ? 'Catalog Courses' : 'Defined Roles'}
                </div>
                <div className="coh-kpi-value tabular-nums">
                  {context === 'academy' ? courses.length : roles.length}
                </div>
              </div>
              <span className="coh-module-badge violet">
                <i className={`bi ${context === 'academy' ? 'bi-journal-bookmark' : 'bi-shield-check'}`} />
              </span>
            </div>
            <div className="small text-muted mt-2">
              {context === 'academy'
                ? `${publishedCourses} published courses`
                : `${permissions.length} registered permissions`}
            </div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card teal">
            <div className="d-flex align-items-start justify-content-between">
              <div>
                <div className="coh-kpi-label">
                  {context === 'academy'
                    ? 'My Enrollments'
                    : context === 'tenant' && billingUsage
                      ? 'Plan Seat Usage'
                      : 'Active Sessions'}
                </div>
                <div className="coh-kpi-value tabular-nums">
                  {context === 'academy'
                    ? myEnrollments.length
                    : context === 'tenant' && billingUsage
                      ? `${billingUsage.usedAccounts}/${billingUsage.maxUsers ?? '∞'}`
                      : activeSessions}
                </div>
              </div>
              <span className="coh-module-badge teal">
                <i className={`bi ${context === 'academy' ? 'bi-mortarboard' : context === 'tenant' ? 'bi-pie-chart' : 'bi-key'}`} />
              </span>
            </div>
            <div className="small text-muted mt-2">
              {context === 'academy'
                ? `${offerings.length} offerings available`
                : context === 'tenant' && billingUsage
                  ? `${billingUsage.remainingAccounts ?? '∞'} seats remaining`
                  : 'Redis instant revocation enabled'}
            </div>
          </div>
        </div>

        <div className="col-sm-6 col-xl-3">
          <div className="coh-kpi-card amber">
            <div className="d-flex align-items-start justify-content-between">
              <div>
                <div className="coh-kpi-label">
                  {context === 'academy'
                    ? 'People Directory'
                    : context === 'tenant' && billingUsage
                      ? 'Academies Quota'
                      : 'Auth Assurance'}
                </div>
                <div className="coh-kpi-value tabular-nums">
                  {context === 'academy'
                    ? persons.length
                    : context === 'tenant' && billingUsage
                      ? `${billingUsage.usedAcademies}/${billingUsage.maxAcademies ?? '∞'}`
                      : currentUser?.mfaEnabled
                        ? 'AAL2'
                        : 'AAL1'}
                </div>
              </div>
              <span className="coh-module-badge amber">
                <i className={`bi ${context === 'academy' ? 'bi-person-badge' : context === 'tenant' ? 'bi-building' : 'bi-shield-lock'}`} />
              </span>
            </div>
            <div className="small text-muted mt-2">
              {context === 'academy'
                ? `${memberships.length} academy memberships`
                : context === 'tenant' && billingUsage
                  ? `${billingUsage.totalBranches} total branches`
                  : currentUser?.mfaEnabled
                    ? 'TOTP 2FA active'
                    : 'Enable 2FA in Security'}
            </div>
          </div>
        </div>
      </div>

      {/* Workflows + Tenant Live Quota Bar or Session Details */}
      <div className="row g-4">
        <div className="col-lg-6">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <span className="fw-semibold small">Quick Workflows</span>
              <span className={`coh-plane-pill ${context}`}>{meta.shortLabel}</span>
            </div>
            <div className="p-3 d-flex flex-column gap-2 coh-stagger">
              {context === 'academy' && (
                <>
                  <Link to="/learning" className="coh-quick-tile">
                    <div className="d-flex align-items-center gap-3">
                      <span className="coh-module-badge teal"><i className="bi bi-mortarboard" /></span>
                      <div>
                        <div className="fw-semibold small">Learning &amp; Classroom</div>
                        <div className="small text-muted">Resume enrolled cohorts and track lesson completion.</div>
                      </div>
                    </div>
                    <i className="bi bi-chevron-right text-muted" />
                  </Link>
                  <Link to="/catalog" className="coh-quick-tile">
                    <div className="d-flex align-items-center gap-3">
                      <span className="coh-module-badge violet"><i className="bi bi-journal-bookmark" /></span>
                      <div>
                        <div className="fw-semibold small">Course Catalog &amp; Curriculum Builder</div>
                        <div className="small text-muted">Author sections, lessons, content blocks, and publish versions.</div>
                      </div>
                    </div>
                    <i className="bi bi-chevron-right text-muted" />
                  </Link>
                  <Link to="/offerings" className="coh-quick-tile">
                    <div className="d-flex align-items-center gap-3">
                      <span className="coh-module-badge amber"><i className="bi bi-calendar3" /></span>
                      <div>
                        <div className="fw-semibold small">Offerings, Cohorts &amp; Sessions</div>
                        <div className="small text-muted">Publish offerings, assign instructors, and manage rosters.</div>
                      </div>
                    </div>
                    <i className="bi bi-chevron-right text-muted" />
                  </Link>
                </>
              )}

              <Link to="/users" className="coh-quick-tile">
                <div className="d-flex align-items-center gap-3">
                  <span className="coh-module-badge indigo"><i className="bi bi-person-plus" /></span>
                  <div>
                    <div className="fw-semibold small">Provision &amp; Manage Identities</div>
                    <div className="small text-muted">Create verified accounts, control lifecycle, and inspect memberships.</div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>

              <Link to="/roles" className="coh-quick-tile">
                <div className="d-flex align-items-center gap-3">
                  <span className="coh-module-badge sky"><i className="bi bi-sliders" /></span>
                  <div>
                    <div className="fw-semibold small">Roles &amp; Permission Matrix</div>
                    <div className="small text-muted">Author least-privilege roles with real-time permission toggles.</div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>

              <Link to="/security" className="coh-quick-tile">
                <div className="d-flex align-items-center gap-3">
                  <span className="coh-module-badge crimson"><i className="bi bi-shield-check" /></span>
                  <div>
                    <div className="fw-semibold small">MFA, Passwords &amp; Sessions</div>
                    <div className="small text-muted">Enroll TOTP 2FA and revoke active device sessions.</div>
                  </div>
                </div>
                <i className="bi bi-chevron-right text-muted" />
              </Link>
            </div>
          </div>
        </div>

        <div className="col-lg-6">
          <div className="coh-card h-100">
            <div className="coh-card-header">
              <span className="fw-semibold small">Session Context &amp; Security</span>
              <span className="small text-muted">Expires {formatUtc(expiresAtUtc)}</span>
            </div>
            <div className="p-4 small d-flex flex-column gap-3">
              {context === 'tenant' && billingUsage && (
                <div className="p-3 rounded-3 border bg-light">
                  <div className="d-flex align-items-center justify-content-between mb-2">
                    <span className="fw-semibold">Plan Quota Snapshot — {billingUsage.planName || 'Unassigned'}</span>
                    <Link to="/billing" className="text-decoration-none">Manage</Link>
                  </div>
                  <div className="mb-2">
                    <div className="d-flex justify-content-between text-muted mb-1">
                      <span>Accounts</span>
                      <span className="tabular-nums">{billingUsage.usedAccounts} / {billingUsage.maxUsers ?? '∞'}</span>
                    </div>
                    <div className="coh-progress">
                      <div
                        className="coh-progress-bar teal"
                        style={{
                          width: `${billingUsage.maxUsers ? Math.min(100, Math.round((billingUsage.usedAccounts / billingUsage.maxUsers) * 100)) : 0}%`,
                        }}
                      />
                    </div>
                  </div>
                  <div>
                    <div className="d-flex justify-content-between text-muted mb-1">
                      <span>Academies</span>
                      <span className="tabular-nums">{billingUsage.usedAcademies} / {billingUsage.maxAcademies ?? '∞'}</span>
                    </div>
                    <div className="coh-progress">
                      <div
                        className="coh-progress-bar indigo"
                        style={{
                          width: `${billingUsage.maxAcademies ? Math.min(100, Math.round((billingUsage.usedAcademies / billingUsage.maxAcademies) * 100)) : 0}%`,
                        }}
                      />
                    </div>
                  </div>
                </div>
              )}

              <div className="row g-3">
                <div className="col-sm-6">
                  <div className="text-muted mb-1" style={{ fontSize: '0.72rem' }}>ACTOR ID</div>
                  <CopyIdChip value={actorId} full />
                </div>
                <div className="col-sm-6">
                  <div className="text-muted mb-1" style={{ fontSize: '0.72rem' }}>CONTEXT BOUNDARY</div>
                  <div className="d-flex align-items-center gap-2">
                    <span className={`coh-plane-pill ${context}`}>{claims?.identity_context || context}</span>
                    {contextId && <CopyIdChip value={contextId} />}
                  </div>
                </div>
                <div className="col-sm-6">
                  <div className="text-muted mb-1" style={{ fontSize: '0.72rem' }}>ACTIVE SESSIONS</div>
                  <div className="fw-semibold tabular-nums">{activeSessions} active device(s)</div>
                </div>
                <div className="col-sm-6">
                  <div className="text-muted mb-1" style={{ fontSize: '0.72rem' }}>ASSURANCE LEVEL</div>
                  <div className="fw-semibold">{currentUser?.mfaEnabled ? 'AAL2 (MFA Verified)' : 'AAL1 (Password)'}</div>
                </div>
              </div>

              <div className="pt-2 border-top">
                <button
                  type="button"
                  className="btn btn-light border btn-sm"
                  onClick={() => setShowClaims((v) => !v)}
                >
                  <i className={`bi bi-${showClaims ? 'eye-slash' : 'code-slash'} me-1`} />
                  {showClaims ? 'Hide Raw JWT Claims' : 'Inspect Decoded JWT Claims'}
                </button>
                {showClaims && (
                  <pre
                    className="p-3 rounded-3 border bg-light font-mono mt-2 mb-0 coh-page-enter"
                    style={{ fontSize: '0.75rem', maxHeight: 240, overflow: 'auto' }}
                  >
                    {JSON.stringify(claims || {}, null, 2)}
                  </pre>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

import React, { useEffect } from 'react';
import { NavLink, Outlet, useLocation } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMeThunk, signOutThunk } from '../../features/auth/authSlice';
import { fetchUsersAndMembershipsThunk, resetUsersState } from '../../features/users/usersSlice';
import { fetchRolesAndPermissionsThunk, resetRolesState } from '../../features/roles/rolesSlice';
import { fetchSessionsThunk } from '../../features/sessions/sessionsSlice';
import { IDENTITY_CONTEXTS } from '../../constants/iamConstants';
import CopyIdChip from '../common/CopyIdChip';

const ROUTE_TITLES = {
  '/overview': 'Security Overview',
  '/users': 'Identities & Memberships',
  '/roles': 'Roles & Permission Matrix',
  '/access': 'Assignments & Delegations',
  '/simulator': 'Authorization Policy Simulator',
  '/academies': 'Tenancy — Academies & Branches',
  '/billing': 'Billing, Plans & Quotas',
  '/security': 'MFA, Passwords & Sessions',
};

export default function AppShell() {
  const dispatch = useDispatch();
  const location = useLocation();
  const { context, currentUser, actorId, tenantId, academyId, useCookieTransport } = useSelector(
    (state) => state.auth
  );
  const meta = IDENTITY_CONTEXTS[context];

  useEffect(() => {
    dispatch(fetchMeThunk());
    dispatch(fetchUsersAndMembershipsThunk());
    dispatch(fetchRolesAndPermissionsThunk());
    dispatch(fetchSessionsThunk());
  }, [context, dispatch]);

  const handleSignOut = async () => {
    await dispatch(signOutThunk({ revokeAllSessions: false }));
    dispatch(resetUsersState());
    dispatch(resetRolesState());
  };

  const pageTitle = ROUTE_TITLES[location.pathname] || 'IAM Console';
  const activeScopeId = context === 'academy' ? academyId : context === 'tenant' ? tenantId : null;

  return (
    <div className="coh-shell">
      <aside className="coh-sidebar">
        <div className="coh-sidebar-brand">
          <div className="d-flex align-items-center gap-2">
            <span
              className="d-inline-flex align-items-center justify-content-center rounded-2 text-white fw-bold"
              style={{ width: 30, height: 30, background: 'var(--coh-accent)', fontSize: '0.9rem' }}
            >
              C
            </span>
            <div>
              <div className="fw-bold text-white lh-1" style={{ fontSize: '0.95rem' }}>
                Cohesio IAM
              </div>
              <div style={{ fontSize: '0.72rem', color: '#94a3b8' }} className="mt-1">
                {meta.label}
              </div>
            </div>
          </div>
        </div>

        <nav className="flex-grow-1 overflow-auto py-2">
          <div className="coh-nav-section-label">Directory</div>
          <NavLink to="/overview" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-grid-1x2" />
            <span>Overview</span>
          </NavLink>
          <NavLink to="/users" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-people" />
            <span>{context === 'platform' ? 'Operators' : 'Accounts & Members'}</span>
          </NavLink>

          <div className="coh-nav-section-label">Access Control</div>
          <NavLink to="/roles" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-shield-check" />
            <span>Roles &amp; Permissions</span>
          </NavLink>
          <NavLink to="/access" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-diagram-3" />
            <span>Assignments &amp; Delegations</span>
          </NavLink>
          <NavLink to="/simulator" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-cpu" />
            <span>Policy Simulator</span>
          </NavLink>

          {context !== 'academy' && (
            <>
              <div className="coh-nav-section-label">Organization &amp; Billing</div>
              <NavLink to="/academies" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-building" />
                <span>{context === 'platform' ? 'Tenants' : 'Academies & Branches'}</span>
              </NavLink>
              <NavLink to="/billing" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-credit-card" />
                <span>{context === 'platform' ? 'Billing Plans' : 'Billing & Quotas'}</span>
              </NavLink>
            </>
          )}

          <div className="coh-nav-section-label">Account &amp; Security</div>
          <NavLink to="/security" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-key" />
            <span>MFA &amp; Sessions</span>
          </NavLink>
          <a
            href="http://localhost:8025"
            target="_blank"
            rel="noreferrer"
            className="coh-nav-link"
          >
            <i className="bi bi-envelope-open" />
            <span>Mailpit Inbox</span>
          </a>
        </nav>

        <div className="p-3 border-top" style={{ borderColor: 'var(--coh-rail-border)' }}>
          <div className="small text-white fw-medium text-truncate">
            {currentUser?.displayName || currentUser?.email || 'Authenticated Actor'}
          </div>
          <div className="small text-truncate mb-2" style={{ color: '#94a3b8', fontSize: '0.75rem' }}>
            {currentUser?.email || actorId}
          </div>
          <button
            type="button"
            className="btn btn-outline-light btn-sm w-100 d-flex align-items-center justify-content-center gap-2"
            onClick={handleSignOut}
          >
            <i className="bi bi-box-arrow-right" />
            <span>Sign Out</span>
          </button>
        </div>
      </aside>

      <div className="coh-main">
        <header className="coh-topbar">
          <div className="d-flex align-items-center gap-3">
            <h1 className="h6 fw-bold mb-0">{pageTitle}</h1>
            <span className="badge text-bg-light border text-secondary fw-medium">{meta.label}</span>
            {activeScopeId && (
              <span className="d-none d-md-inline-flex align-items-center gap-1 small text-muted">
                <span>{context === 'academy' ? 'Academy:' : 'Tenant:'}</span>
                <CopyIdChip value={activeScopeId} />
              </span>
            )}
          </div>

          <div className="d-flex align-items-center gap-3 small">
            <span className="d-none d-sm-inline-flex align-items-center gap-1 text-muted">
              <i className={`bi ${useCookieTransport ? 'bi-shield-lock text-success' : 'bi-braces'}`} />
              <span>{useCookieTransport ? 'HttpOnly Cookie' : 'JSON Token'}</span>
            </span>
          </div>
        </header>

        <main className="coh-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

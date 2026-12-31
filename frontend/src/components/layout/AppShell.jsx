import React, { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMeThunk, signOutThunk } from '../../features/auth/authSlice';
import { fetchUsersAndMembershipsThunk, resetUsersState } from '../../features/users/usersSlice';
import { fetchRolesAndPermissionsThunk, resetRolesState } from '../../features/roles/rolesSlice';
import { fetchSessionsThunk, resetSessionsState } from '../../features/sessions/sessionsSlice';
import { fetchAcademyOverviewMetricsThunk, resetLmsState } from '../../features/lms/lmsSlice';
import { IDENTITY_CONTEXTS } from '../../constants/iamConstants';
import CopyIdChip from '../common/CopyIdChip';
import ErrorBoundary from '../common/ErrorBoundary';

const ROUTE_TITLES = {
  '/overview': 'Workspace Overview',
  '/users': 'Identities & Memberships',
  '/roles': 'Roles & Permission Matrix',
  '/access': 'Assignments & Delegations',
  '/simulator': 'Authorization Policy Simulator',
  '/academies': 'Tenancy — Organizations & Branches',
  '/billing': 'Billing, Plans & Quotas',
  '/people': 'People & Academic Profiles',
  '/catalog': 'Course Catalog & Curriculum',
  '/offerings': 'Offerings, Cohorts & Sessions',
  '/learning': 'Learning & My Classroom',
  '/resources': 'Resources Library & Schedule',
  '/profile': 'My Profile',
  '/security': 'MFA, Passwords & Sessions',
};

function resolvePageTitle(pathname) {
  if (ROUTE_TITLES[pathname]) return ROUTE_TITLES[pathname];
  if (pathname.startsWith('/catalog/')) return 'Course Authoring Studio';
  if (pathname.startsWith('/learning/enrollments/')) return 'Classroom Player';
  return 'Cohesio Workspace';
}

export default function AppShell() {
  const dispatch = useDispatch();
  const location = useLocation();
  const [mobileNavOpen, setMobileNavOpen] = useState(false);

  const { context, currentUser, actorId, tenantId, academyId, academyName, useCookieTransport } =
    useSelector((state) => state.auth);
  const meta = IDENTITY_CONTEXTS[context];

  useEffect(() => {
    dispatch(fetchMeThunk());
    dispatch(fetchUsersAndMembershipsThunk());
    dispatch(fetchRolesAndPermissionsThunk());
    dispatch(fetchSessionsThunk());
    if (context === 'academy' && academyId) {
      dispatch(fetchAcademyOverviewMetricsThunk());
    }
  }, [context, academyId, dispatch]);

  useEffect(() => {
    setMobileNavOpen(false);
  }, [location.pathname]);

  const handleSignOut = async () => {
    await dispatch(signOutThunk({ revokeAllSessions: false }));
    dispatch(resetUsersState());
    dispatch(resetRolesState());
    dispatch(resetSessionsState());
    dispatch(resetLmsState());
  };

  const pageTitle = resolvePageTitle(location.pathname);
  const activeScopeId = context === 'academy' ? academyId : context === 'tenant' ? tenantId : null;
  const userDisplay = currentUser?.displayName || currentUser?.email || 'Authenticated User';
  const userInitials = userDisplay
    .split(/\s+/)
    .slice(0, 2)
    .map((p) => p[0]?.toUpperCase() || '')
    .join('') || 'C';

  return (
    <div className="coh-shell">
      <div
        className={`coh-sidebar-overlay ${mobileNavOpen ? 'open' : ''}`}
        onClick={() => setMobileNavOpen(false)}
      />

      <aside className={`coh-sidebar ${mobileNavOpen ? 'open' : ''}`}>
        <div className="coh-sidebar-brand d-flex align-items-center justify-content-between">
          <div className="d-flex align-items-center gap-2 min-w-0">
            <span className="coh-brand-mark">C</span>
            <div className="min-w-0">
              <div className="fw-bold text-white lh-1 coh-display" style={{ fontSize: '1rem' }}>
                Cohesio
              </div>
              <div
                className="text-truncate mt-1"
                style={{ fontSize: '0.72rem', color: '#94a3b8' }}
              >
                {context === 'academy' && academyName ? academyName : meta.label}
              </div>
            </div>
          </div>
          <button
            type="button"
            className="btn btn-sm text-light d-lg-none p-1"
            onClick={() => setMobileNavOpen(false)}
            aria-label="Close navigation"
          >
            <i className="bi bi-x-lg" />
          </button>
        </div>

        <nav className="flex-grow-1 overflow-auto py-2">
          <div className="coh-nav-section-label">Workspace</div>
          <NavLink to="/overview" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-grid-1x2" />
            <span>Overview</span>
          </NavLink>

          {context === 'academy' && (
            <>
              <div className="coh-nav-section-label">Academic LMS</div>
              <NavLink to="/learning" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-mortarboard" />
                <span>Learning &amp; Classroom</span>
              </NavLink>
              <NavLink to="/catalog" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-journal-bookmark" />
                <span>Course Catalog</span>
              </NavLink>
              <NavLink to="/offerings" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-calendar3" />
                <span>Offerings &amp; Cohorts</span>
              </NavLink>
              <NavLink to="/resources" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-folder2-open" />
                <span>Resources &amp; Schedule</span>
              </NavLink>
              <NavLink to="/people" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
                <i className="bi bi-person-lines-fill" />
                <span>People &amp; Profiles</span>
              </NavLink>
              {academyId && (
                <Link to={`/academy/${academyId}/catalog`} className="coh-nav-link">
                  <i className="bi bi-globe2" />
                  <span>Public Storefront</span>
                </Link>
              )}
            </>
          )}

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

          <div className="coh-nav-section-label">Identity &amp; Access</div>
          <NavLink to="/users" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-people" />
            <span>{context === 'platform' ? 'Operators' : 'Accounts & Members'}</span>
          </NavLink>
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

          <div className="coh-nav-section-label">Account &amp; Security</div>
          <NavLink to="/security" className={({ isActive }) => `coh-nav-link ${isActive ? 'active' : ''}`}>
            <i className="bi bi-key" />
            <span>MFA &amp; Sessions</span>
          </NavLink>
        </nav>

        <div className="p-3 border-top" style={{ borderColor: 'var(--coh-rail-border)' }}>
          <div className="d-flex align-items-center gap-2 mb-3">
            <span
              className="rounded-circle d-inline-flex align-items-center justify-content-center text-white fw-semibold flex-shrink-0"
              style={{
                width: 34,
                height: 34,
                fontSize: '0.78rem',
                background: 'linear-gradient(135deg, #4f46e5, #0d9488)',
              }}
            >
              {userInitials}
            </span>
            <div className="min-w-0">
              <div className="small text-white fw-medium text-truncate">{userDisplay}</div>
              <div className="small text-truncate" style={{ color: '#94a3b8', fontSize: '0.73rem' }}>
                {currentUser?.email || actorId}
              </div>
            </div>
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
          <div className="d-flex align-items-center gap-2 gap-sm-3 min-w-0">
            <button
              type="button"
              className="btn btn-light border btn-sm coh-mobile-toggle"
              onClick={() => setMobileNavOpen(true)}
              aria-label="Open navigation"
            >
              <i className="bi bi-list fs-6" />
            </button>
            <h1 className="h6 fw-bold mb-0 text-truncate">{pageTitle}</h1>
            <span className={`coh-plane-pill ${context} d-none d-sm-inline-flex`}>
              {meta.shortLabel}
            </span>
            {activeScopeId && (
              <span className="d-none d-lg-inline-flex align-items-center gap-1 small text-muted">
                <span>{context === 'academy' ? 'Academy:' : 'Tenant:'}</span>
                <CopyIdChip value={activeScopeId} />
              </span>
            )}
          </div>

          <div className="d-flex align-items-center gap-3 small flex-shrink-0">
            <span className="d-none d-md-inline-flex align-items-center gap-1 text-muted">
              <i className={`bi ${useCookieTransport ? 'bi-shield-lock-fill text-success' : 'bi-braces'}`} />
              <span>{useCookieTransport ? 'HttpOnly Cookie' : 'Bearer Token'}</span>
            </span>
          </div>
        </header>

        <main className="coh-content">
          <ErrorBoundary>
            <div key={location.pathname} className="coh-page-enter">
              <Outlet />
            </div>
          </ErrorBoundary>
        </main>
      </div>
    </div>
  );
}

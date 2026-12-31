import React, { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMeThunk, setResolvedAcademy, signOutThunk } from '../../features/auth/authSlice';
import { fetchMyEnrollmentsThunk, fetchMyProfileThunk, resetLmsState } from '../../features/lms/lmsSlice';
import { fetchSessionsThunk, resetSessionsState } from '../../features/sessions/sessionsSlice';
import { resetUsersState } from '../../features/users/usersSlice';
import { resetRolesState } from '../../features/roles/rolesSlice';
import { lmsApi } from '../../api/lmsApi';
import { getAcademyInitials } from '../../utils/portalAccess';
import ErrorBoundary from '../common/ErrorBoundary';

export default function CampusShell({ tier }) {
  const dispatch = useDispatch();
  const navigate = useNavigate();
  const location = useLocation();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const { academyId, academyName, currentUser } = useSelector((state) => state.auth);
  const { myProfile } = useSelector((state) => state.lms);

  useEffect(() => {
    dispatch(fetchMeThunk());
    dispatch(fetchMyProfileThunk());
    dispatch(fetchMyEnrollmentsThunk());
    dispatch(fetchSessionsThunk());

    if (academyId && !academyName) {
      lmsApi
        .getPublicAcademyProfile(academyId)
        .then((res) => dispatch(setResolvedAcademy(res.data)))
        .catch(() => {});
    }
  }, [academyId, academyName, dispatch]);

  useEffect(() => {
    setMobileMenuOpen(false);
  }, [location.pathname]);

  const handleSignOut = async () => {
    const targetAcademyId = academyId;
    await dispatch(signOutThunk({ revokeAllSessions: false }));
    dispatch(resetUsersState());
    dispatch(resetRolesState());
    dispatch(resetSessionsState());
    dispatch(resetLmsState());
    navigate(targetAcademyId ? `/academy/${targetAcademyId}/login` : '/explore', { replace: true });
  };

  const displayName = academyName || 'Learning Campus';
  const initials = getAcademyInitials(displayName);
  const userName =
    myProfile?.person
      ? `${myProfile.person.firstName || ''} ${myProfile.person.lastName || ''}`.trim()
      : currentUser?.displayName || currentUser?.email || 'Member';
  const userInitials = getAcademyInitials(userName);
  const isInstructor = tier === 'instructor';

  const navItems = isInstructor
    ? [
        { to: '/learning', label: 'My Learning', icon: 'bi-mortarboard' },
        { to: '/catalog', label: 'Courses', icon: 'bi-journal-bookmark' },
        { to: '/offerings', label: 'Cohorts & Sessions', icon: 'bi-calendar3' },
        { to: '/resources', label: 'Resources', icon: 'bi-folder2-open' },
        { to: '/profile', label: 'Profile', icon: 'bi-person' },
        { to: '/security', label: 'Security', icon: 'bi-shield-lock' },
      ]
    : [
        { to: '/learning', label: 'My Learning', icon: 'bi-mortarboard' },
        {
          to: academyId ? `/academy/${academyId}/catalog` : '/explore',
          label: 'Browse Courses',
          icon: 'bi-compass',
          externalLike: true,
        },
        { to: '/resources', label: 'Resources & Schedule', icon: 'bi-folder2-open' },
        { to: '/profile', label: 'My Profile', icon: 'bi-person' },
        { to: '/security', label: 'Security', icon: 'bi-shield-lock' },
      ];

  return (
    <div className="min-vh-100 d-flex flex-column" style={{ background: 'var(--coh-canvas)' }}>
      {/* Clean White-Label Top Navigation Bar */}
      <header className="coh-topbar position-sticky top-0" style={{ zIndex: 1030 }}>
        <div className="d-flex align-items-center gap-3 min-w-0">
          <button
            type="button"
            className="btn btn-light border btn-sm d-lg-none"
            onClick={() => setMobileMenuOpen((v) => !v)}
            aria-label="Toggle navigation"
          >
            <i className={`bi ${mobileMenuOpen ? 'bi-x-lg' : 'bi-list'}`} />
          </button>

          <Link to="/learning" className="d-flex align-items-center gap-2 text-decoration-none text-dark min-w-0">
            <span
              className="rounded-3 d-inline-flex align-items-center justify-content-center text-white fw-bold flex-shrink-0"
              style={{
                width: 34,
                height: 34,
                fontSize: '0.88rem',
                background: 'linear-gradient(135deg, #0f766e, #0d9488)',
              }}
            >
              {initials}
            </span>
            <div className="min-w-0">
              <div className="fw-bold lh-1 coh-display text-truncate">{displayName}</div>
              <div className="text-muted mt-1 d-none d-sm-block" style={{ fontSize: '0.72rem' }}>
                {isInstructor ? 'Instructor Studio' : 'Student Portal'}
              </div>
            </div>
          </Link>

          <nav className="d-none d-lg-flex align-items-center gap-1 ms-3">
            {navItems.map((item) =>
              item.externalLike ? (
                <Link
                  key={item.to}
                  to={item.to}
                  className="btn btn-sm btn-light border-0 text-secondary d-inline-flex align-items-center gap-1 px-3"
                >
                  <i className={`bi ${item.icon}`} />
                  <span>{item.label}</span>
                </Link>
              ) : (
                <NavLink
                  key={item.to}
                  to={item.to}
                  className={({ isActive }) =>
                    `btn btn-sm border-0 d-inline-flex align-items-center gap-1 px-3 ${
                      isActive ? 'btn-teal text-white' : 'btn-light text-secondary'
                    }`
                  }
                >
                  <i className={`bi ${item.icon}`} />
                  <span>{item.label}</span>
                </NavLink>
              )
            )}
          </nav>
        </div>

        <div className="d-flex align-items-center gap-2 flex-shrink-0">
          <Link to="/profile" className="d-none d-sm-flex align-items-center gap-2 text-decoration-none text-dark me-1">
            <span
              className="rounded-circle d-inline-flex align-items-center justify-content-center text-white fw-semibold"
              style={{
                width: 32,
                height: 32,
                fontSize: '0.75rem',
                background: isInstructor
                  ? 'linear-gradient(135deg, #4f46e5, #6366f1)'
                  : 'linear-gradient(135deg, #0d9488, #0284c7)',
              }}
            >
              {userInitials}
            </span>
            <span className="small fw-medium d-none d-md-inline text-truncate" style={{ maxWidth: 160 }}>
              {userName}
            </span>
          </Link>
          <button
            type="button"
            className="btn btn-outline-secondary btn-sm d-inline-flex align-items-center gap-1"
            onClick={handleSignOut}
          >
            <i className="bi bi-box-arrow-right" />
            <span className="d-none d-sm-inline">Sign Out</span>
          </button>
        </div>
      </header>

      {/* Mobile Collapsible Nav */}
      {mobileMenuOpen && (
        <div className="bg-white border-bottom shadow-sm p-2 d-lg-none">
          <div className="d-flex flex-column gap-1">
            {navItems.map((item) =>
              item.externalLike ? (
                <Link
                  key={item.to}
                  to={item.to}
                  className="btn btn-sm btn-light text-start d-flex align-items-center gap-2 px-3 py-2"
                >
                  <i className={`bi ${item.icon}`} />
                  <span>{item.label}</span>
                </Link>
              ) : (
                <NavLink
                  key={item.to}
                  to={item.to}
                  className={({ isActive }) =>
                    `btn btn-sm text-start d-flex align-items-center gap-2 px-3 py-2 ${
                      isActive ? 'btn-teal text-white' : 'btn-light text-dark'
                    }`
                  }
                >
                  <i className={`bi ${item.icon}`} />
                  <span>{item.label}</span>
                </NavLink>
              )
            )}
          </div>
        </div>
      )}

      {/* Main Campus Content */}
      <main className="coh-content flex-grow-1 w-100 mx-auto" style={{ maxWidth: 1320 }}>
        <ErrorBoundary>
          <div key={location.pathname} className="coh-page-enter">
            <Outlet />
          </div>
        </ErrorBoundary>
      </main>

      <footer className="py-3 px-4 border-top bg-white text-center small text-muted">
        {displayName}
      </footer>
    </div>
  );
}

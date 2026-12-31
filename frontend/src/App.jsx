import React, { Suspense, lazy, useEffect, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMeThunk, setResolvedAcademy } from './features/auth/authSlice';
import { fetchMyProfileThunk, resetLmsState } from './features/lms/lmsSlice';
import { resetUsersState } from './features/users/usersSlice';
import { resetRolesState } from './features/roles/rolesSlice';
import { resetSessionsState } from './features/sessions/sessionsSlice';
import { lmsApi } from './api/lmsApi';
import { isCampusUser, resolvePortalTier } from './utils/portalAccess';
import AppShell from './components/layout/AppShell';
import ToastStack from './components/common/ToastStack';
import { PageLoadingFallback } from './components/common/SkeletonLoader';

const HomePage = lazy(() => import('./pages/HomePage'));
const AuthPortalPage = lazy(() => import('./pages/AuthPortalPage'));
const AcademyAuthPage = lazy(() => import('./pages/AcademyAuthPage'));
const VerifyEmailPage = lazy(() => import('./pages/VerifyEmailPage'));
const PublicStorefrontPage = lazy(() => import('./pages/PublicStorefrontPage'));
const PublicCourseDetailPage = lazy(() => import('./pages/PublicCourseDetailPage'));
const CampusShell = lazy(() => import('./components/layout/CampusShell'));
const MyProfilePage = lazy(() => import('./pages/MyProfilePage'));
const OverviewPage = lazy(() => import('./pages/OverviewPage'));
const UsersPage = lazy(() => import('./pages/UsersPage'));
const RolesPage = lazy(() => import('./pages/RolesPage'));
const AccessControlPage = lazy(() => import('./pages/AccessControlPage'));
const PolicySimulatorPage = lazy(() => import('./pages/PolicySimulatorPage'));
const AcademiesPage = lazy(() => import('./pages/AcademiesPage'));
const BillingPage = lazy(() => import('./pages/BillingPage'));
const PeoplePage = lazy(() => import('./pages/PeoplePage'));
const CatalogPage = lazy(() => import('./pages/CatalogPage'));
const CourseStudioPage = lazy(() => import('./pages/CourseStudioPage'));
const OfferingsPage = lazy(() => import('./pages/OfferingsPage'));
const LearningPage = lazy(() => import('./pages/LearningPage'));
const ClassroomPlayerPage = lazy(() => import('./pages/ClassroomPlayerPage'));
const ResourcesHubPage = lazy(() => import('./pages/ResourcesHubPage'));
const SecurityPage = lazy(() => import('./pages/SecurityPage'));

function isLocalHostname(hostname) {
  if (!hostname) return true;
  const h = hostname.toLowerCase();
  if (h === 'localhost' || h === '::1' || h === '[::1]') return true;
  return /^\d{1,3}(\.\d{1,3}){3}$/.test(h);
}

export default function App() {
  const dispatch = useDispatch();
  const { accessToken, context, academyId, currentUser } = useSelector((s) => s.auth);
  const { myProfile } = useSelector((s) => s.lms);
  const isAuthenticated = Boolean(accessToken);

  const [customDomainAcademy, setCustomDomainAcademy] = useState(null);

  useEffect(() => {
    const host = window.location.hostname;
    if (isLocalHostname(host)) return;
    let active = true;
    lmsApi
      .resolveAcademyByHostname(host)
      .then((res) => {
        if (!active || !res.data?.academyId) return;
        setCustomDomainAcademy(res.data);
        dispatch(setResolvedAcademy(res.data));
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [dispatch]);

  useEffect(() => {
    if (isAuthenticated) {
      dispatch(fetchMeThunk());
      if (context === 'academy' && academyId) {
        dispatch(fetchMyProfileThunk());
      }
    } else {
      dispatch(resetUsersState());
      dispatch(resetRolesState());
      dispatch(resetSessionsState());
      dispatch(resetLmsState());
    }
  }, [isAuthenticated, context, academyId, dispatch]);

  const portalTier = isAuthenticated
    ? resolvePortalTier(context, currentUser, myProfile)
    : 'anonymous';

  const unauthenticatedRoot = customDomainAcademy?.academyId ? (
    <Navigate to={`/academy/${customDomainAcademy.academyId}/catalog`} replace />
  ) : (
    <HomePage />
  );

  return (
    <BrowserRouter>
      <ToastStack />
      <Suspense fallback={<div className="p-4"><PageLoadingFallback /></div>}>
        {!isAuthenticated ? (
          <Routes>
            <Route path="/" element={unauthenticatedRoot} />
            <Route path="/home" element={unauthenticatedRoot} />
            <Route path="/console/login" element={<AuthPortalPage />} />
            <Route path="/login" element={<AuthPortalPage />} />
            <Route path="/verify-email" element={<VerifyEmailPage />} />
            <Route path="/explore" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId" element={<Navigate to="catalog" replace />} />
            <Route path="/academy/:academyId/catalog" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId/courses/:slug" element={<PublicCourseDetailPage />} />
            <Route path="/academy/:academyId/login" element={<AcademyAuthPage initialMode="signin" />} />
            <Route path="/academy/:academyId/register" element={<AcademyAuthPage initialMode="register" />} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        ) : portalTier === 'loading' ? (
          <div className="p-4">
            <PageLoadingFallback />
          </div>
        ) : isCampusUser(portalTier) ? (
          <Routes>
            <Route path="/verify-email" element={<VerifyEmailPage />} />
            <Route path="/explore" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId/catalog" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId/courses/:slug" element={<PublicCourseDetailPage />} />
            <Route path="/" element={<CampusShell tier={portalTier} />}>
              <Route index element={<Navigate to="/learning" replace />} />
              <Route path="learning" element={<LearningPage />} />
              <Route path="learning/enrollments/:enrollmentId" element={<ClassroomPlayerPage />} />
              <Route path="resources" element={<ResourcesHubPage />} />
              <Route path="profile" element={<MyProfilePage />} />
              <Route path="security" element={<SecurityPage />} />
              {portalTier === 'instructor' && (
                <>
                  <Route path="catalog" element={<CatalogPage />} />
                  <Route path="catalog/:courseId" element={<CourseStudioPage />} />
                  <Route path="offerings" element={<OfferingsPage />} />
                </>
              )}
              <Route path="*" element={<Navigate to="/learning" replace />} />
            </Route>
          </Routes>
        ) : (
          <Routes>
            <Route path="/home" element={<HomePage />} />
            <Route path="/verify-email" element={<VerifyEmailPage />} />
            <Route path="/explore" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId/catalog" element={<PublicStorefrontPage />} />
            <Route path="/academy/:academyId/courses/:slug" element={<PublicCourseDetailPage />} />
            <Route path="/" element={<AppShell />}>
              <Route index element={<Navigate to="/overview" replace />} />
              <Route path="overview" element={<OverviewPage />} />
              <Route path="users" element={<UsersPage />} />
              <Route path="roles" element={<RolesPage />} />
              <Route path="access" element={<AccessControlPage />} />
              <Route path="simulator" element={<PolicySimulatorPage />} />
              <Route path="academies" element={<AcademiesPage />} />
              <Route path="billing" element={<BillingPage />} />
              <Route path="people" element={<PeoplePage />} />
              <Route path="catalog" element={<CatalogPage />} />
              <Route path="catalog/:courseId" element={<CourseStudioPage />} />
              <Route path="offerings" element={<OfferingsPage />} />
              <Route path="resources" element={<ResourcesHubPage />} />
              <Route path="learning" element={<LearningPage />} />
              <Route path="learning/enrollments/:enrollmentId" element={<ClassroomPlayerPage />} />
              <Route path="profile" element={<MyProfilePage />} />
              <Route path="security" element={<SecurityPage />} />
              <Route path="*" element={<Navigate to="/overview" replace />} />
            </Route>
          </Routes>
        )}
      </Suspense>
    </BrowserRouter>
  );
}

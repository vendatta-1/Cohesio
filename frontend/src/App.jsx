import React, { useEffect } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { fetchMeThunk } from './features/auth/authSlice';
import { resetUsersState } from './features/users/usersSlice';
import { resetRolesState } from './features/roles/rolesSlice';
import { resetSessionsState } from './features/sessions/sessionsSlice';
import AppShell from './components/layout/AppShell';
import ToastStack from './components/common/ToastStack';
import AuthPortalPage from './pages/AuthPortalPage';
import VerifyEmailPage from './pages/VerifyEmailPage';
import OverviewPage from './pages/OverviewPage';
import UsersPage from './pages/UsersPage';
import RolesPage from './pages/RolesPage';
import AccessControlPage from './pages/AccessControlPage';
import PolicySimulatorPage from './pages/PolicySimulatorPage';
import AcademiesPage from './pages/AcademiesPage';
import BillingPage from './pages/BillingPage';
import SecurityPage from './pages/SecurityPage';

export default function App() {
  const dispatch = useDispatch();
  const { accessToken, context, academyId } = useSelector((s) => s.auth);
  const isAuthenticated = Boolean(accessToken);

  useEffect(() => {
    if (isAuthenticated) {
      dispatch(fetchMeThunk());
    } else {
      dispatch(resetUsersState());
      dispatch(resetRolesState());
      dispatch(resetSessionsState());
    }
  }, [isAuthenticated, context, academyId, dispatch]);

  return (
    <BrowserRouter>
      <ToastStack />
      {!isAuthenticated ? (
        <Routes>
          <Route path="/login" element={<AuthPortalPage />} />
          <Route path="/verify-email" element={<VerifyEmailPage />} />
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      ) : (
        <Routes>
          <Route path="/verify-email" element={<VerifyEmailPage />} />
          <Route path="/" element={<AppShell />}>
            <Route index element={<Navigate to="/overview" replace />} />
            <Route path="overview" element={<OverviewPage />} />
            <Route path="users" element={<UsersPage />} />
            <Route path="roles" element={<RolesPage />} />
            <Route path="access" element={<AccessControlPage />} />
            <Route path="simulator" element={<PolicySimulatorPage />} />
            <Route path="academies" element={<AcademiesPage />} />
            <Route path="billing" element={<BillingPage />} />
            <Route path="security" element={<SecurityPage />} />
            <Route path="*" element={<Navigate to="/overview" replace />} />
          </Route>
        </Routes>
      )}
    </BrowserRouter>
  );
}

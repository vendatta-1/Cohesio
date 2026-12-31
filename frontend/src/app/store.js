import { configureStore } from '@reduxjs/toolkit';
import uiReducer from '../features/ui/uiSlice';
import authReducer, { clearAuthSession, tokensRefreshed } from '../features/auth/authSlice';
import usersReducer from '../features/users/usersSlice';
import rolesReducer from '../features/roles/rolesSlice';
import sessionsReducer from '../features/sessions/sessionsSlice';
import lmsReducer from '../features/lms/lmsSlice';
import { configureAuthBridge } from '../api/axiosClient';

export const store = configureStore({
  reducer: {
    ui: uiReducer,
    auth: authReducer,
    users: usersReducer,
    roles: rolesReducer,
    sessions: sessionsReducer,
    lms: lmsReducer,
  },
});

configureAuthBridge({
  getAccessToken: () => store.getState().auth.accessToken,
  getContext: () => store.getState().auth.context,
  getAcademyId: () => store.getState().auth.academyId,
  getRefreshToken: () => store.getState().auth.refreshToken,
  useCookieTransport: () => store.getState().auth.useCookieTransport,
  onTokensRefreshed: (tokens) => store.dispatch(tokensRefreshed(tokens)),
  onAuthExpired: () => store.dispatch(clearAuthSession()),
});

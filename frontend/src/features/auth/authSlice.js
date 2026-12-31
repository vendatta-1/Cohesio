import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { iamApi } from '../../api/iamApi';
import { extractApiError } from '../../api/axiosClient';
import { pushToast } from '../ui/uiSlice';

// Only non-sensitive public academy discovery hint is persisted in sessionStorage (NEVER tokens).
function readStoredAcademy() {
  try {
    return {
      academyId: sessionStorage.getItem('coh_academy_id') || '',
      academyName: sessionStorage.getItem('coh_academy_name') || '',
    };
  } catch {
    return { academyId: '', academyName: '' };
  }
}

function writeStoredAcademy(id, name) {
  try {
    if (id) sessionStorage.setItem('coh_academy_id', id);
    else sessionStorage.removeItem('coh_academy_id');
    if (name) sessionStorage.setItem('coh_academy_name', name);
    else sessionStorage.removeItem('coh_academy_name');
  } catch {
    // Ignore storage unavailability
  }
}

export const signInThunk = createAsyncThunk(
  'auth/signIn',
  async ({ context, email, password, tenantId, academyId, useCookie }, { rejectWithValue }) => {
    try {
      const res = await iamApi.signIn({ context, email, password, tenantId, academyId, useCookie });
      const outcome = res.data;

      if (outcome?.mfaChallengeId && !outcome?.tokens?.accessToken) {
        return {
          mfaRequired: true,
          mfaChallengeId: outcome.mfaChallengeId,
          context,
          tenantId,
          academyId,
          useCookie,
        };
      }

      if (!outcome?.tokens?.accessToken) {
        return rejectWithValue({
          status: 401,
          code: 'AUTH_INCOMPLETE',
          title: 'Sign-in did not complete',
          detail: 'Verify your credentials and account status.',
        });
      }

      return {
        mfaRequired: false,
        context,
        tenantId: context === 'tenant' ? outcome.contextId || tenantId : tenantId,
        academyId: context === 'academy' ? outcome.contextId || academyId : academyId,
        useCookie,
        accessToken: outcome.tokens.accessToken,
        refreshToken: outcome.tokens.refreshToken || '',
        expiresAtUtc: outcome.tokens.accessTokenExpiresAtUtc,
        actorId: outcome.actorId,
        contextId: outcome.contextId,
        assuranceLevel: outcome.assuranceLevel,
      };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const verifyMfaThunk = createAsyncThunk(
  'auth/verifyMfa',
  async ({ code, useRecoveryCode }, { getState, rejectWithValue }) => {
    try {
      const { context, academyId, mfaChallengeId, useCookieTransport } = getState().auth;
      const res = await iamApi.verifyMfa({
        context,
        academyId,
        challengeId: mfaChallengeId,
        code,
        useRecoveryCode,
        useCookie: useCookieTransport,
      });
      const outcome = res.data;
      if (!outcome?.tokens?.accessToken) {
        return rejectWithValue({
          status: 401,
          code: 'MFA_FAILED',
          title: 'Verification failed',
          detail: 'Invalid verification code or expired challenge.',
        });
      }
      return {
        accessToken: outcome.tokens.accessToken,
        refreshToken: outcome.tokens.refreshToken || '',
        expiresAtUtc: outcome.tokens.accessTokenExpiresAtUtc,
        actorId: outcome.actorId,
        contextId: outcome.contextId,
        assuranceLevel: outcome.assuranceLevel,
      };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const fetchMeThunk = createAsyncThunk(
  'auth/fetchMe',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      const res = await iamApi.getMe({ context, academyId });
      return res.data;
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const signOutThunk = createAsyncThunk(
  'auth/signOut',
  async ({ revokeAllSessions = false } = {}, { getState, dispatch }) => {
    const { context, academyId } = getState().auth;
    try {
      await iamApi.signOut({ context, academyId, revokeAllSessions });
    } catch {
      // Clear local session regardless
    }
    dispatch(
      pushToast({
        variant: 'info',
        title: 'Signed out',
        message: revokeAllSessions
          ? 'All active device sessions have been revoked.'
          : 'Your current session has been ended securely.',
      })
    );
    return true;
  }
);

export const changePasswordThunk = createAsyncThunk(
  'auth/changePassword',
  async ({ currentPassword, newPassword }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.changePassword({ context, academyId, currentPassword, newPassword });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Password updated',
          message: 'Password changed and other active sessions were revoked.',
        })
      );
      return true;
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

const storedAcademy = readStoredAcademy();

const initialState = {
  context: 'platform',
  tenantId: '',
  academyId: storedAcademy.academyId,
  academyName: storedAcademy.academyName,
  useCookieTransport: true,
  accessToken: null,
  refreshToken: '',
  expiresAtUtc: null,
  actorId: null,
  contextId: null,
  assuranceLevel: null,
  mfaChallengeId: null,
  currentUser: null,
  loading: false,
  error: null,
};

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    setAuthContext(state, action) {
      state.context = action.payload;
      state.mfaChallengeId = null;
      state.error = null;
    },
    setScopeIds(state, action) {
      if (action.payload.tenantId !== undefined) state.tenantId = action.payload.tenantId;
      if (action.payload.academyId !== undefined) {
        state.academyId = action.payload.academyId;
        writeStoredAcademy(action.payload.academyId, state.academyName);
      }
      if (action.payload.academyName !== undefined) {
        state.academyName = action.payload.academyName;
        writeStoredAcademy(state.academyId, action.payload.academyName);
      }
    },
    setResolvedAcademy(state, action) {
      state.academyId = action.payload.academyId || '';
      state.academyName = action.payload.displayName || action.payload.name || '';
      if (action.payload.tenantId) state.tenantId = action.payload.tenantId;
      writeStoredAcademy(state.academyId, state.academyName);
    },
    setUseCookieTransport(state, action) {
      state.useCookieTransport = action.payload;
    },
    cancelMfaChallenge(state) {
      state.mfaChallengeId = null;
      state.error = null;
    },
    tokensRefreshed(state, action) {
      state.accessToken = action.payload.accessToken;
      if (action.payload.refreshToken) state.refreshToken = action.payload.refreshToken;
      state.expiresAtUtc = action.payload.accessTokenExpiresAtUtc || state.expiresAtUtc;
    },
    clearAuthSession(state) {
      state.accessToken = null;
      state.refreshToken = '';
      state.expiresAtUtc = null;
      state.actorId = null;
      state.contextId = null;
      state.mfaChallengeId = null;
      state.currentUser = null;
    },
    clearAuthError(state) {
      state.error = null;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(signInThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(signInThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.context = action.payload.context;
        state.tenantId = action.payload.tenantId;
        state.academyId = action.payload.academyId;
        if (action.payload.context === 'academy' && action.payload.academyId) {
          writeStoredAcademy(action.payload.academyId, state.academyName);
        }
        state.useCookieTransport = action.payload.useCookie;

        if (action.payload.mfaRequired) {
          state.mfaChallengeId = action.payload.mfaChallengeId;
          return;
        }

        state.mfaChallengeId = null;
        state.accessToken = action.payload.accessToken;
        state.refreshToken = action.payload.refreshToken;
        state.expiresAtUtc = action.payload.expiresAtUtc;
        state.actorId = action.payload.actorId;
        state.contextId = action.payload.contextId;
        state.assuranceLevel = action.payload.assuranceLevel;
      })
      .addCase(signInThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(verifyMfaThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(verifyMfaThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.mfaChallengeId = null;
        state.accessToken = action.payload.accessToken;
        state.refreshToken = action.payload.refreshToken;
        state.expiresAtUtc = action.payload.expiresAtUtc;
        state.actorId = action.payload.actorId;
        state.contextId = action.payload.contextId;
        if (state.context === 'tenant' && action.payload.contextId) {
          state.tenantId = action.payload.contextId;
        }
        if (state.context === 'academy' && action.payload.contextId) {
          state.academyId = action.payload.contextId;
          writeStoredAcademy(action.payload.contextId, state.academyName);
        }
        state.assuranceLevel = action.payload.assuranceLevel;
      })
      .addCase(verifyMfaThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(fetchMeThunk.fulfilled, (state, action) => {
        state.currentUser = action.payload;
      })
      .addCase(signOutThunk.fulfilled, (state) => {
        state.accessToken = null;
        state.refreshToken = '';
        state.expiresAtUtc = null;
        state.actorId = null;
        state.contextId = null;
        state.mfaChallengeId = null;
        state.currentUser = null;
        state.error = null;
      });
  },
});

export const {
  setAuthContext,
  setScopeIds,
  setResolvedAcademy,
  setUseCookieTransport,
  cancelMfaChallenge,
  tokensRefreshed,
  clearAuthSession,
  clearAuthError,
} = authSlice.actions;

export default authSlice.reducer;

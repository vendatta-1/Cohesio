import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { iamApi } from '../../api/iamApi';
import { extractApiError } from '../../api/axiosClient';
import { pushToast } from '../ui/uiSlice';

export const fetchSessionsThunk = createAsyncThunk(
  'sessions/fetch',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      const res = await iamApi.listSessions({ context, academyId });
      return Array.isArray(res.data) ? res.data : [];
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const revokeSessionThunk = createAsyncThunk(
  'sessions/revoke',
  async (sessionId, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.revokeSession({ context, academyId, sessionId });
      dispatch(
        pushToast({
          variant: 'warning',
          title: 'Session revoked',
          message: 'Revoked immediately in PostgreSQL and Redis denylist.',
        })
      );
      return sessionId;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(
        pushToast({
          variant: 'danger',
          title: parsed.title,
          message: parsed.detail,
          correlationId: parsed.correlationId,
        })
      );
      return rejectWithValue(parsed);
    }
  }
);

const sessionsSlice = createSlice({
  name: 'sessions',
  initialState: {
    items: [],
    loading: false,
    revokingId: null,
    error: null,
  },
  reducers: {
    resetSessionsState(state) {
      state.items = [];
      state.error = null;
      state.revokingId = null;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(fetchSessionsThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchSessionsThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.items = action.payload;
      })
      .addCase(fetchSessionsThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(revokeSessionThunk.pending, (state, action) => {
        state.revokingId = action.meta.arg;
      })
      .addCase(revokeSessionThunk.fulfilled, (state, action) => {
        state.revokingId = null;
        const id = action.payload;
        state.items = state.items.map((s) =>
          (s.sessionId || s.id) === id
            ? { ...s, isActive: false, revokedAtUtc: new Date().toISOString() }
            : s
        );
      })
      .addCase(revokeSessionThunk.rejected, (state) => {
        state.revokingId = null;
      });
  },
});

export const { resetSessionsState } = sessionsSlice.actions;
export default sessionsSlice.reducer;

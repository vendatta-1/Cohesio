import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { iamApi } from '../../api/iamApi';
import { extractApiError } from '../../api/axiosClient';
import { pushToast } from '../ui/uiSlice';

export const fetchUsersAndMembershipsThunk = createAsyncThunk(
  'users/fetchAll',
  async ({ pageNumber = 1, pageSize = 50, status = '' } = {}, { getState, rejectWithValue }) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      const [usersRes, membershipsRes] = await Promise.all([
        iamApi.listUsers({ context, academyId, pageNumber, pageSize, status }),
        iamApi.listMemberships({ context, tenantId, academyId }),
      ]);

      const raw = usersRes.data;
      const items = Array.isArray(raw) ? raw : raw?.items || raw?.data || [];
      const totalCount = Array.isArray(raw) ? items.length : raw?.totalCount ?? items.length;
      const memberships = Array.isArray(membershipsRes.data) ? membershipsRes.data : [];

      return { items, totalCount, pageNumber, memberships };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const provisionUserThunk = createAsyncThunk(
  'users/provision',
  async (
    { email, displayName, initialPassword, activateImmediately, requireEmailConfirmation = true },
    { getState, dispatch, rejectWithValue }
  ) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      const res = await iamApi.provisionUser({
        context,
        tenantId,
        academyId,
        email,
        displayName,
        initialPassword,
        activateImmediately,
        requireEmailConfirmation,
      });
      const createdId = res.data;
      dispatch(
        pushToast({
          variant: 'success',
          title: requireEmailConfirmation ? 'Account created — verification email sent' : 'Identity provisioned',
          message: requireEmailConfirmation
            ? `A welcome and email confirmation link has been sent to ${email}.`
            : `Created '${displayName}' (${email}) and activated immediately.`,
        })
      );
      dispatch(fetchUsersAndMembershipsThunk());
      return createdId;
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

export const transitionUserLifecycleThunk = createAsyncThunk(
  'users/transitionLifecycle',
  async ({ userId, action }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.transitionUserLifecycle({ context, academyId, userId, action });
      const detail = await iamApi.getUserById({ context, academyId, userId });
      dispatch(
        pushToast({
          variant: 'success',
          title: `Account ${action}d`,
          message:
            action === 'suspend' || action === 'deactivate'
              ? 'Status updated and active JWT sessions were revoked in Redis.'
              : 'Account status updated cleanly.',
        })
      );
      return detail.data;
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

export const transitionMembershipLifecycleThunk = createAsyncThunk(
  'users/transitionMembership',
  async ({ membershipId, action, reason }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.transitionMembershipLifecycle({ context, academyId, membershipId, action, reason });
      dispatch(
        pushToast({
          variant: 'success',
          title: `Membership ${action}d`,
          message: 'Membership lifecycle state updated.',
        })
      );
      dispatch(fetchUsersAndMembershipsThunk());
      return membershipId;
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

export const createMembershipThunk = createAsyncThunk(
  'users/createMembership',
  async ({ accountId, activateImmediately = true }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      await iamApi.createMembership({ context, tenantId, academyId, accountId, activateImmediately });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Membership created',
          message: 'Account now holds an active context membership.',
        })
      );
      dispatch(fetchUsersAndMembershipsThunk());
      return accountId;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
      return rejectWithValue(parsed);
    }
  }
);

export const fetchUserAssignmentsThunk = createAsyncThunk(
  'users/fetchAssignments',
  async (subjectId, { getState, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      const res = await iamApi.listRoleAssignments({ context, academyId, subjectId });
      return { subjectId, assignments: Array.isArray(res.data) ? res.data : [] };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

const usersSlice = createSlice({
  name: 'users',
  initialState: {
    items: [],
    memberships: [],
    assignmentsBySubject: {},
    totalCount: 0,
    pageNumber: 1,
    loading: false,
    submitting: false,
    lastCreatedId: null,
    error: null,
  },
  reducers: {
    resetUsersState(state) {
      state.items = [];
      state.memberships = [];
      state.assignmentsBySubject = {};
      state.totalCount = 0;
      state.lastCreatedId = null;
      state.error = null;
    },
    clearLastCreatedUser(state) {
      state.lastCreatedId = null;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(fetchUsersAndMembershipsThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchUsersAndMembershipsThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.items = action.payload.items;
        state.totalCount = action.payload.totalCount;
        state.pageNumber = action.payload.pageNumber;
        state.memberships = action.payload.memberships;
      })
      .addCase(fetchUsersAndMembershipsThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(provisionUserThunk.pending, (state) => {
        state.submitting = true;
      })
      .addCase(provisionUserThunk.fulfilled, (state, action) => {
        state.submitting = false;
        state.lastCreatedId = action.payload || null;
      })
      .addCase(provisionUserThunk.rejected, (state) => {
        state.submitting = false;
      })
      .addCase(transitionUserLifecycleThunk.pending, (state) => {
        state.submitting = true;
      })
      .addCase(transitionUserLifecycleThunk.fulfilled, (state, action) => {
        state.submitting = false;
        const updated = action.payload;
        const idx = state.items.findIndex((u) => u.id === updated.id);
        if (idx >= 0) state.items[idx] = updated;
      })
      .addCase(transitionUserLifecycleThunk.rejected, (state) => {
        state.submitting = false;
      })
      .addCase(fetchUserAssignmentsThunk.fulfilled, (state, action) => {
        state.assignmentsBySubject[action.payload.subjectId] = action.payload.assignments;
      });
  },
});

export const { resetUsersState, clearLastCreatedUser } = usersSlice.actions;
export default usersSlice.reducer;

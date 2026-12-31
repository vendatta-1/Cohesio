import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import { iamApi } from '../../api/iamApi';
import { extractApiError } from '../../api/axiosClient';
import { pushToast } from '../ui/uiSlice';
import { fetchUserAssignmentsThunk } from '../users/usersSlice';

export const fetchRolesAndPermissionsThunk = createAsyncThunk(
  'roles/fetchAll',
  async (_, { getState, rejectWithValue }) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      const [rolesRes, permsRes] = await Promise.all([
        iamApi.listRoles({ context, tenantId, academyId }),
        iamApi.listPermissions({ context, academyId }),
      ]);
      const rawRoles = rolesRes.data;
      const roles = Array.isArray(rawRoles) ? rawRoles : rawRoles?.items || rawRoles?.data || [];
      const permissions = Array.isArray(permsRes.data) ? permsRes.data : [];
      return { roles, permissions };
    } catch (error) {
      return rejectWithValue(extractApiError(error));
    }
  }
);

export const createRoleThunk = createAsyncThunk(
  'roles/create',
  async ({ code, name, description }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      const res = await iamApi.createRole({ context, tenantId, academyId, code, name, description });
      const createdId = res.data;
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Role created',
          message: `Role '${name}' (${code}) is ready for permission assignment.`,
        })
      );
      dispatch(fetchRolesAndPermissionsThunk());
      return createdId;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
      return rejectWithValue(parsed);
    }
  }
);

export const toggleRolePermissionThunk = createAsyncThunk(
  'roles/togglePermission',
  async ({ roleId, permission, granted }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      if (granted) {
        await iamApi.addPermissionToRole({ context, academyId, roleId, permissionCode: permission.code });
      } else {
        await iamApi.removePermissionFromRole({ context, academyId, roleId, permissionId: permission.id });
      }
      const updated = await iamApi.getRoleById({ context, academyId, roleId });
      dispatch(
        pushToast({
          variant: 'success',
          title: granted ? 'Permission granted' : 'Permission removed',
          message: `${permission.code}`,
        })
      );
      return updated.data;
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

export const transitionRoleLifecycleThunk = createAsyncThunk(
  'roles/transitionLifecycle',
  async ({ roleId, action }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.transitionRoleLifecycle({ context, roleId, action });
      const updated = await iamApi.getRoleById({ context, academyId, roleId });
      dispatch(pushToast({ variant: 'success', title: `Role ${action}d`, message: updated.data.name }));
      return updated.data;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
      return rejectWithValue(parsed);
    }
  }
);

export const assignRoleThunk = createAsyncThunk(
  'roles/assign',
  async ({ subjectId, roleId, scopeType, scopeId, effectiveUntilUtc }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, tenantId, academyId } = getState().auth;
      const res = await iamApi.assignRole({
        context,
        tenantId,
        academyId,
        subjectId,
        roleId,
        scopeType,
        scopeId,
        effectiveUntilUtc,
      });
      dispatch(
        pushToast({
          variant: 'success',
          title: 'Role assigned',
          message: 'Scoped role assignment is now active.',
        })
      );
      dispatch(fetchUserAssignmentsThunk(subjectId));
      return res.data;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
      return rejectWithValue(parsed);
    }
  }
);

export const revokeRoleAssignmentThunk = createAsyncThunk(
  'roles/revokeAssignment',
  async ({ subjectId, assignmentId, reason }, { getState, dispatch, rejectWithValue }) => {
    try {
      const { context, academyId } = getState().auth;
      await iamApi.revokeRoleAssignment({ context, academyId, assignmentId, reason });
      dispatch(
        pushToast({
          variant: 'warning',
          title: 'Assignment revoked',
          message: 'Effective permissions updated immediately.',
        })
      );
      if (subjectId) dispatch(fetchUserAssignmentsThunk(subjectId));
      return assignmentId;
    } catch (error) {
      const parsed = extractApiError(error);
      dispatch(pushToast({ variant: 'danger', title: parsed.title, message: parsed.detail }));
      return rejectWithValue(parsed);
    }
  }
);

const rolesSlice = createSlice({
  name: 'roles',
  initialState: {
    items: [],
    permissions: [],
    loading: false,
    mutatingPermissionId: null,
    submitting: false,
    lastCreatedId: null,
    error: null,
  },
  reducers: {
    resetRolesState(state) {
      state.items = [];
      state.permissions = [];
      state.lastCreatedId = null;
      state.error = null;
    },
    clearLastCreatedRole(state) {
      state.lastCreatedId = null;
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(fetchRolesAndPermissionsThunk.pending, (state) => {
        state.loading = true;
        state.error = null;
      })
      .addCase(fetchRolesAndPermissionsThunk.fulfilled, (state, action) => {
        state.loading = false;
        state.items = action.payload.roles;
        state.permissions = action.payload.permissions;
      })
      .addCase(fetchRolesAndPermissionsThunk.rejected, (state, action) => {
        state.loading = false;
        state.error = action.payload;
      })
      .addCase(createRoleThunk.pending, (state) => {
        state.submitting = true;
      })
      .addCase(createRoleThunk.fulfilled, (state, action) => {
        state.submitting = false;
        state.lastCreatedId = action.payload || null;
      })
      .addCase(createRoleThunk.rejected, (state) => {
        state.submitting = false;
      })
      .addCase(toggleRolePermissionThunk.pending, (state, action) => {
        state.mutatingPermissionId = action.meta.arg.permission.id;
      })
      .addCase(toggleRolePermissionThunk.fulfilled, (state, action) => {
        state.mutatingPermissionId = null;
        const updated = action.payload;
        const idx = state.items.findIndex((r) => r.id === updated.id);
        if (idx >= 0) state.items[idx] = updated;
      })
      .addCase(toggleRolePermissionThunk.rejected, (state) => {
        state.mutatingPermissionId = null;
      })
      .addCase(transitionRoleLifecycleThunk.fulfilled, (state, action) => {
        const updated = action.payload;
        const idx = state.items.findIndex((r) => r.id === updated.id);
        if (idx >= 0) state.items[idx] = updated;
      })
      .addCase(assignRoleThunk.pending, (state) => {
        state.submitting = true;
      })
      .addCase(assignRoleThunk.fulfilled, (state) => {
        state.submitting = false;
      })
      .addCase(assignRoleThunk.rejected, (state) => {
        state.submitting = false;
      });
  },
});

export const { resetRolesState, clearLastCreatedRole } = rolesSlice.actions;
export default rolesSlice.reducer;

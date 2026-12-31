import axiosClient from './axiosClient';

function authHeaders(useCookie) {
  return useCookie ? { 'X-Auth-Transport': 'cookie' } : {};
}

export const iamApi = {
  // ---------------- HEALTH ----------------
  getHealth() {
    return axiosClient.get('/health', { skipAuth: true });
  },

  // ---------------- AUTHENTICATION ----------------
  signIn({ context, email, password, tenantId, academyId, useCookie }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/auth/sign-in',
        { email, password },
        { skipAuth: true, headers: authHeaders(useCookie) }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/auth/sign-in',
        { email, password, requestedTenantId: tenantId || null },
        { skipAuth: true, headers: authHeaders(useCookie) }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/login`,
      { academyId, identifier: email, password },
      { skipAuth: true, headers: authHeaders(useCookie) }
    );
  },

  verifyMfa({ context, academyId, challengeId, code, useRecoveryCode = false, useCookie = true }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/auth/mfa/verify',
        { challengeId, code, useRecoveryCode },
        { skipAuth: true, headers: authHeaders(useCookie) }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/auth/mfa/verify',
        { challengeId, code, useRecoveryCode },
        { skipAuth: true, headers: authHeaders(useCookie) }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/mfa/verify`,
      { academyId, challengeId, code, useRecoveryCode },
      { skipAuth: true, headers: authHeaders(useCookie) }
    );
  },

  forgotPassword({ context, academyId, email }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/password/forgot', { email }, { skipAuth: true });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/password/forgot', { email }, { skipAuth: true });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/password/recovery`,
      { academyId, email },
      { skipAuth: true }
    );
  },

  resetPassword({ context, academyId, email, token, newPassword }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/auth/password/reset',
        { email, token, newPassword },
        { skipAuth: true }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/auth/password/reset',
        { email, token, newPassword },
        { skipAuth: true }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/password/reset`,
      { academyId, email, token, newPassword },
      { skipAuth: true }
    );
  },

  registerAcademyStudent({ academyId, email, password, displayName }) {
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/registration/students`,
      { academyId, email, password, displayName },
      { skipAuth: true }
    );
  },

  verifyEmail({ context, academyId, email, token }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/email/verify', { email, token }, { skipAuth: true });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/email/verify', { email, token }, { skipAuth: true });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/email/verify`,
      { academyId, email, token },
      { skipAuth: true }
    );
  },

  resendEmailVerification({ context, academyId, email }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/email/resend', { email }, { skipAuth: true });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/email/resend', { email }, { skipAuth: true });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/email/resend`,
      { academyId, email },
      { skipAuth: true }
    );
  },

  verifyAcademyEmail({ academyId, email, token }) {
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/auth/email/verify`,
      { academyId, email, token },
      { skipAuth: true }
    );
  },

  getMe({ context, academyId }) {
    if (context === 'platform') return axiosClient.get('/api/platform/v1/auth/me');
    if (context === 'tenant') return axiosClient.get('/api/v1/tenant-iam/me');
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/auth/me`);
  },

  signOut({ context, academyId, revokeAllSessions = false }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/sign-out', { revokeAllSessions });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/sign-out', { revokeAllSessions });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/auth/logout`, {
      academyId,
      revokeAllSessions,
    });
  },

  changePassword({ context, academyId, currentPassword, newPassword }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/password/change', { currentPassword, newPassword });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/password/change', { currentPassword, newPassword });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/auth/password/change`, {
      academyId,
      currentPassword,
      newPassword,
    });
  },

  // ---------------- MFA ENROLLMENT ----------------
  beginMfaEnrollment({ context, academyId }) {
    if (context === 'platform') return axiosClient.post('/api/platform/v1/auth/mfa/enrollment');
    if (context === 'tenant') return axiosClient.post('/api/v1/tenant-iam/auth/mfa/enrollment');
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/auth/mfa/enrollment`);
  },

  confirmMfaEnrollment({ context, academyId, verificationCode }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/mfa/enrollment/confirm', { verificationCode });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/mfa/enrollment/confirm', { verificationCode });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/auth/mfa/enrollment/confirm`, {
      academyId,
      verificationCode,
    });
  },

  disableMfa({ context, academyId, currentPassword }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/auth/mfa/disable', { currentPassword });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/auth/mfa/disable', { currentPassword });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/auth/mfa/disable`, {
      academyId,
      currentPassword,
    });
  },

  // ---------------- USERS / OPERATORS / ACCOUNTS ----------------
  listUsers({ context, academyId, pageNumber = 1, pageSize = 50, status = '' }) {
    if (context === 'platform') {
      const params = { pageNumber, pageSize };
      if (status !== '') params.status = status;
      return axiosClient.get('/api/platform/v1/operators', { params });
    }
    if (context === 'tenant') {
      return axiosClient.get('/api/v1/tenant-iam/accounts');
    }
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/accounts`);
  },

  getUserById({ context, academyId, userId }) {
    if (context === 'platform') return axiosClient.get(`/api/platform/v1/operators/${userId}`);
    if (context === 'tenant') return axiosClient.get(`/api/v1/tenant-iam/accounts/${userId}`);
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/accounts/${userId}`);
  },

  provisionUser({
    context,
    tenantId,
    academyId,
    email,
    displayName,
    initialPassword,
    activateImmediately,
    requireEmailConfirmation = true,
  }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/operators/provision',
        { email, displayName, initialPassword, activateImmediately, requireEmailConfirmation },
        { idempotent: true }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/accounts/provision',
        {
          email,
          displayName,
          initialPassword,
          initialTenantId: tenantId || null,
          activateImmediately,
          requireEmailConfirmation,
        },
        { idempotent: true }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/accounts/provision`,
      { academyId, email, displayName, initialPassword, activateImmediately, requireEmailConfirmation },
      { idempotent: true }
    );
  },

  transitionUserLifecycle({ context, academyId, userId, action }) {
    if (context === 'platform') return axiosClient.post(`/api/platform/v1/operators/${userId}/${action}`);
    if (context === 'tenant') return axiosClient.post(`/api/v1/tenant-iam/accounts/${userId}/${action}`);
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/accounts/${userId}/${action}`);
  },

  // ---------------- MEMBERSHIPS (TENANT & ACADEMY) ----------------
  listMemberships({ context, tenantId, academyId }) {
    if (context === 'tenant') {
      return axiosClient.get('/api/v1/tenant-iam/memberships', {
        params: tenantId ? { tenantId } : undefined,
      });
    }
    if (context === 'academy') {
      return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/memberships`);
    }
    return Promise.resolve({ data: [] });
  },

  createMembership({ context, tenantId, academyId, accountId, activateImmediately = true }) {
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/memberships',
        { tenantAccountId: accountId, tenantId, activateImmediately },
        { idempotent: true }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/memberships`,
      { academyId, academyAccountId: accountId, activateImmediately },
      { idempotent: true }
    );
  },

  transitionMembershipLifecycle({ context, academyId, membershipId, action, reason = null }) {
    const body = action === 'revoke' ? { reason } : undefined;
    if (context === 'tenant') {
      return axiosClient.post(`/api/v1/tenant-iam/memberships/${membershipId}/${action}`, body);
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/memberships/${membershipId}/${action}`, body);
  },

  // ---------------- ROLES & PERMISSIONS ----------------
  listRoles({ context, tenantId, academyId }) {
    if (context === 'platform') {
      return axiosClient.get('/api/platform/v1/roles', { params: { pageNumber: 1, pageSize: 100 } });
    }
    if (context === 'tenant') {
      return axiosClient.get('/api/v1/tenant-iam/roles', {
        params: tenantId ? { tenantId } : undefined,
      });
    }
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/roles`);
  },

  listPermissions({ context, academyId }) {
    if (context === 'platform') return axiosClient.get('/api/platform/v1/permissions');
    if (context === 'tenant') return axiosClient.get('/api/v1/tenant-iam/permissions');
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/permissions`);
  },

  getRoleById({ context, academyId, roleId }) {
    if (context === 'platform') return axiosClient.get(`/api/platform/v1/roles/${roleId}`);
    if (context === 'tenant') return axiosClient.get(`/api/v1/tenant-iam/roles/${roleId}`);
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/roles/${roleId}`);
  },

  createRole({ context, tenantId, academyId, code, name, description }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/roles',
        { code, name, description, isSystemDefined: false },
        { idempotent: true }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/roles',
        { tenantId, code, name, description },
        { idempotent: true }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/roles`,
      { academyId, code, name, description, isSystemRole: false, isProtected: false },
      { idempotent: true }
    );
  },

  addPermissionToRole({ context, academyId, roleId, permissionCode }) {
    if (context === 'platform') {
      return axiosClient.post(`/api/platform/v1/roles/${roleId}/permissions`, { permissionCode });
    }
    if (context === 'tenant') {
      return axiosClient.post(`/api/v1/tenant-iam/roles/${roleId}/permissions`, { permissionCode });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/roles/${roleId}/permissions`, {
      permissionCode,
    });
  },

  removePermissionFromRole({ context, academyId, roleId, permissionId }) {
    if (context === 'platform') {
      return axiosClient.delete(`/api/platform/v1/roles/${roleId}/permissions/${permissionId}`);
    }
    if (context === 'tenant') {
      return axiosClient.delete(`/api/v1/tenant-iam/roles/${roleId}/permissions/${permissionId}`);
    }
    return axiosClient.delete(
      `/api/v1/academy/iam/academies/${academyId}/roles/${roleId}/permissions/${permissionId}`
    );
  },

  transitionRoleLifecycle({ context, roleId, action }) {
    if (context === 'platform') return axiosClient.post(`/api/platform/v1/roles/${roleId}/${action}`);
    if (context === 'tenant') return axiosClient.post(`/api/v1/tenant-iam/roles/${roleId}/${action}`);
    return Promise.reject(new Error('Role lifecycle toggle is managed on Platform and Tenant IAM.'));
  },

  // ---------------- ROLE ASSIGNMENTS ----------------
  listRoleAssignments({ context, academyId, subjectId }) {
    if (context === 'platform') {
      return axiosClient.get(`/api/platform/v1/operators/${subjectId}/role-assignments`);
    }
    if (context === 'tenant') {
      return axiosClient.get(`/api/v1/tenant-iam/memberships/${subjectId}/role-assignments`);
    }
    return axiosClient.get(
      `/api/v1/academy/iam/academies/${academyId}/memberships/${subjectId}/role-assignments`
    );
  },

  assignRole({ context, tenantId, academyId, subjectId, roleId, scopeType, scopeId, effectiveUntilUtc }) {
    if (context === 'platform') {
      return axiosClient.post(
        '/api/platform/v1/role-assignments',
        {
          targetOperatorId: subjectId,
          roleId,
          scopeType: Number(scopeType),
          scopeId: scopeId || null,
          effectiveUntilUtc: effectiveUntilUtc || null,
          activateImmediately: true,
        },
        { idempotent: true }
      );
    }
    if (context === 'tenant') {
      return axiosClient.post(
        '/api/v1/tenant-iam/role-assignments',
        {
          tenantId,
          membershipId: subjectId,
          roleId,
          scopeType: Number(scopeType),
          scopeId: scopeId || tenantId,
          effectiveUntilUtc: effectiveUntilUtc || null,
          activateImmediately: true,
        },
        { idempotent: true }
      );
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/role-assignments`,
      {
        academyId,
        membershipId: subjectId,
        roleId,
        scopeType: Number(scopeType),
        scopeId: scopeId || academyId,
        effectiveUntilUtc: effectiveUntilUtc || null,
        activateImmediately: true,
      },
      { idempotent: true }
    );
  },

  revokeRoleAssignment({ context, academyId, assignmentId, reason }) {
    if (context === 'platform') {
      return axiosClient.post(`/api/platform/v1/role-assignments/${assignmentId}/revoke`, { reason });
    }
    if (context === 'tenant') {
      return axiosClient.post(`/api/v1/tenant-iam/role-assignments/${assignmentId}/revoke`, { reason });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/role-assignments/${assignmentId}/revoke`,
      { reason }
    );
  },

  // ---------------- DELEGATIONS ----------------
  createDelegation({ context, tenantId, academyId, payload }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/delegations', payload, { idempotent: true });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/delegations', { ...payload, tenantId }, { idempotent: true });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/delegations`,
      { ...payload, academyId },
      { idempotent: true }
    );
  },

  revokeDelegation({ context, academyId, delegationId, reason }) {
    if (context === 'platform') {
      return axiosClient.post(`/api/platform/v1/delegations/${delegationId}/revoke`, { reason });
    }
    if (context === 'tenant') {
      return axiosClient.post(`/api/v1/tenant-iam/delegations/${delegationId}/revoke`, { reason });
    }
    return axiosClient.post(
      `/api/v1/academy/iam/academies/${academyId}/delegations/${delegationId}/revoke`,
      { reason }
    );
  },

  // ---------------- AUTHORIZATION POLICY SIMULATOR ----------------
  evaluateAuthorization({ context, tenantId, academyId, accountId, membershipId, permissionCode, scopeType, scopeId, allowInheritance }) {
    if (context === 'platform') {
      return axiosClient.post('/api/platform/v1/authorization/evaluate', {
        operatorId: accountId,
        permissionCode,
        scopeType: Number(scopeType),
        scopeId: scopeId || null,
        allowPlatformWideInheritance: allowInheritance,
      });
    }
    if (context === 'tenant') {
      return axiosClient.post('/api/v1/tenant-iam/authorization/evaluate', {
        accountId,
        membershipId,
        tenantId,
        permissionCode,
        scopeType: Number(scopeType),
        scopeId: scopeId || tenantId,
        allowTenantWideInheritance: allowInheritance,
      });
    }
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/authorization/evaluate`, {
      accountId,
      membershipId,
      permissionCode,
      scopeType: Number(scopeType),
      scopeId: scopeId || academyId,
      allowAcademyWideInheritance: allowInheritance,
    });
  },

  // ---------------- SESSIONS ----------------
  listSessions({ context, academyId }) {
    if (context === 'platform') return axiosClient.get('/api/platform/v1/sessions');
    if (context === 'tenant') return axiosClient.get('/api/v1/tenant-iam/sessions');
    return axiosClient.get(`/api/v1/academy/iam/academies/${academyId}/sessions`);
  },

  revokeSession({ context, academyId, sessionId }) {
    if (context === 'platform') return axiosClient.post(`/api/platform/v1/sessions/${sessionId}/revoke`);
    if (context === 'tenant') return axiosClient.post(`/api/v1/tenant-iam/sessions/${sessionId}/revoke`);
    return axiosClient.post(`/api/v1/academy/iam/academies/${academyId}/sessions/${sessionId}/revoke`);
  },

  // ---------------- TENANCY (TENANTS, ACADEMIES, BRANCHES, DOMAINS) ----------------
  listTenants() {
    return axiosClient.get('/api/platform/v1/tenants');
  },

  createTenant({ name, legalName, organizationType }) {
    return axiosClient.post(
      '/api/platform/v1/tenants',
      { name, legalName: legalName || null, organizationType: organizationType || null },
      { idempotent: true }
    );
  },

  suspendTenant(tenantId) {
    return axiosClient.post(`/api/platform/v1/tenants/${tenantId}/suspend`);
  },

  reactivateTenant(tenantId) {
    return axiosClient.post(`/api/platform/v1/tenants/${tenantId}/reactivate`);
  },

  listAcademies(tenantId) {
    return axiosClient.get('/api/v1/tenant/academies', {
      params: tenantId ? { tenantId } : undefined,
    });
  },

  createAcademy({ tenantId, name, displayName, primaryHostname, databaseIdentifier }) {
    return axiosClient.post(
      '/api/v1/tenant/academies',
      {
        tenantId,
        name,
        displayName: displayName || null,
        primaryHostname: primaryHostname || null,
        databaseIdentifier: databaseIdentifier || null,
      },
      { idempotent: true }
    );
  },

  listBranches(academyId) {
    return axiosClient.get(`/api/v1/tenant/academies/${academyId}/branches`);
  },

  createBranch({ academyId, name, code, location }) {
    return axiosClient.post(
      `/api/v1/tenant/academies/${academyId}/branches`,
      { academyId, name, code: code || null, location: location || null },
      { idempotent: true }
    );
  },

  registerAcademyDomain({ academyId, hostname, domainType = 1, isPrimary = false }) {
    return axiosClient.post(`/api/v1/tenant/academies/${academyId}/domains`, {
      academyId,
      hostname,
      domainType: Number(domainType),
      isPrimary,
    });
  },

  // ---------------- TENANT & ACADEMY ADMINISTRATOR BOOTSTRAP ----------------
  listAcademyAdministrators(academyId) {
    return axiosClient.get(`/api/v1/tenant-iam/academies/${academyId}/administrators`);
  },

  bootstrapAcademyAdministrator({
    academyId,
    email,
    displayName,
    initialPassword,
    activateImmediately = true,
    requireEmailConfirmation = true,
  }) {
    return axiosClient.post(
      `/api/v1/tenant-iam/academies/${academyId}/administrators`,
      { academyId, email, displayName, initialPassword, activateImmediately, requireEmailConfirmation },
      { idempotent: true }
    );
  },

  listTenantAdministrators(tenantId) {
    return axiosClient.get(`/api/platform/v1/tenants/${tenantId}/administrators`);
  },

  bootstrapTenantAdministrator({
    tenantId,
    email,
    displayName,
    initialPassword,
    activateImmediately = true,
    requireEmailConfirmation = true,
  }) {
    return axiosClient.post(
      `/api/platform/v1/tenants/${tenantId}/administrators`,
      { tenantId, email, displayName, initialPassword, activateImmediately, requireEmailConfirmation },
      { idempotent: true }
    );
  },

  // ---------------- BILLING, PLANS, QUOTAS & INVOICES ----------------
  listPublicPlans() {
    return axiosClient.get('/api/v1/public/plans', { skipAuth: true });
  },

  createBillingPlan({ code, name, description, price, currency, billingInterval, maxAcademies, maxBranchesPerAcademy, maxUsers }) {
    return axiosClient.post(
      '/api/platform/v1/billing/plans',
      {
        code,
        name,
        description: description || null,
        price: Number(price),
        currency: currency || 'USD',
        billingInterval: Number(billingInterval),
        maxAcademies: Number(maxAcademies),
        maxBranchesPerAcademy: Number(maxBranchesPerAcademy),
        maxUsers: Number(maxUsers),
      },
      { idempotent: true }
    );
  },

  publishPlanVersion({ planId, price, currency, billingInterval, maxAcademies, maxBranchesPerAcademy, maxUsers }) {
    return axiosClient.post(`/api/platform/v1/billing/plans/${planId}/versions`, {
      planId,
      price: Number(price),
      currency: currency || 'USD',
      billingInterval: Number(billingInterval),
      maxAcademies: Number(maxAcademies),
      maxBranchesPerAcademy: Number(maxBranchesPerAcademy),
      maxUsers: Number(maxUsers),
    });
  },

  getTenantBillingUsage() {
    return axiosClient.get('/api/v1/tenant/billing/usage');
  },

  subscribeTenant({ planVersionId, startAsTrial = false }) {
    return axiosClient.post(
      '/api/v1/tenant/billing/subscribe',
      { planVersionId, startAsTrial },
      { idempotent: true }
    );
  },

  listTenantInvoices() {
    return axiosClient.get('/api/v1/tenant/billing/invoices');
  },

  recordPayment({ billingRecordId, provider = 'Manual', providerReference }) {
    return axiosClient.post(
      '/api/v1/tenant/billing/payments',
      { billingRecordId, provider, providerReference: providerReference || null },
      { idempotent: true }
    );
  },
};

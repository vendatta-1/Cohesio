export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5080';

export const DEFAULT_IDS = {
  tenantId: import.meta.env.VITE_DEFAULT_TENANT_ID || '11111111-1111-1111-1111-111111111111',
  academyId: import.meta.env.VITE_DEFAULT_ACADEMY_ID || '22222222-2222-2222-2222-222222222222',
  branchId: import.meta.env.VITE_DEFAULT_BRANCH_ID || '33333333-3333-3333-3333-333333333333',
};

export const IDENTITY_CONTEXTS = {
  platform: {
    key: 'platform',
    label: 'Platform IAM',
    badgeClass: 'bg-dark',
    devEmail: 'platform.admin@cohesio.local',
    devPassword: 'DevPlatform!2026',
    passwordHint: 'Min 12 chars, upper, lower, digit & special character',
    userEntityLabel: 'Platform Operator',
  },
  tenant: {
    key: 'tenant',
    label: 'Tenant IAM',
    badgeClass: 'bg-primary',
    devEmail: 'tenant.admin@cohesio.local',
    devPassword: 'DevTenant!2026',
    passwordHint: 'Min 10 chars, upper, lower, digit & special character',
    userEntityLabel: 'Tenant Account',
  },
  academy: {
    key: 'academy',
    label: 'Academy IAM',
    badgeClass: 'bg-success',
    devEmail: 'academy.admin@cohesio.local',
    devPassword: 'DevAcademy!2026',
    passwordHint: 'Min 8 chars, upper, lower & digit',
    userEntityLabel: 'Academy Account',
  },
};

export const PERMISSION_CATALOGS = {
  platform: [
    'platform.operators.view',
    'platform.operators.create',
    'platform.operators.activate',
    'platform.operators.suspend',
    'platform.operators.reactivate',
    'platform.operators.deactivate',
    'platform.roles.view',
    'platform.roles.create',
    'platform.roles.update',
    'platform.roles.deactivate',
    'platform.roles.permissions.manage',
    'platform.roles.assign',
    'platform.roles.revoke',
    'platform.tenants.view',
    'platform.tenants.create',
    'platform.tenants.suspend',
    'platform.tenants.reactivate',
    'platform.subscriptions.manage',
  ],
  tenant: [
    'tenant.members.read',
    'tenant.members.invite',
    'tenant.members.manage',
    'tenant.members.activate',
    'tenant.members.suspend',
    'tenant.members.revoke',
    'tenant.roles.read',
    'tenant.roles.manage',
    'tenant.roles.assign',
    'tenant.roles.revoke',
    'tenant.academies.read',
    'tenant.academies.provision',
    'tenant.academies.manage',
    'tenant.billing.read',
    'tenant.billing.manage',
    'tenant.billing.invoices.read',
  ],
  academy: [
    'academy.accounts.read',
    'academy.accounts.update',
    'academy.accounts.suspend',
    'academy.accounts.reactivate',
    'academy.accounts.deactivate',
    'academy.memberships.read',
    'academy.memberships.manage',
    'academy.roles.read',
    'academy.roles.create',
    'academy.roles.update',
    'academy.roles.delete',
    'academy.roles.permissions.manage',
    'academy.roles.assign',
    'academy.roles.revoke',
    'academy.roles.assignments.read',
    'people.persons.read',
    'people.persons.manage',
    'people.profiles.manage',
    'catalog.courses.read',
    'catalog.courses.manage',
    'catalog.courses.publish',
    'catalog.categories.manage',
    'offerings.offerings.read',
    'offerings.offerings.manage',
    'offerings.offerings.publish',
    'offerings.availability.approve',
    'offerings.cohorts.manage',
    'learning.enrollments.read',
    'learning.enrollments.manage',
    'learning.progress.read',
  ],
};

export const SCOPE_OPTIONS = {
  platform: [
    { value: 1, label: 'Platform-Wide (1)', requiresScopeId: false },
    { value: 2, label: 'Tenant Scope (2)', requiresScopeId: true },
    { value: 3, label: 'Academy Scope (3)', requiresScopeId: true },
    { value: 4, label: 'Resource Scope (4)', requiresScopeId: true },
  ],
  tenant: [
    { value: 1, label: 'Tenant-Wide (1)', requiresScopeId: true },
    { value: 2, label: 'Academy Scope (2)', requiresScopeId: true },
    { value: 3, label: 'Resource Scope (3)', requiresScopeId: true },
  ],
  academy: [
    { value: 1, label: 'Academy-Wide (1)', requiresScopeId: true },
    { value: 2, label: 'Branch Scope (2)', requiresScopeId: true },
    { value: 3, label: 'Resource Scope (3)', requiresScopeId: true },
  ],
};

export const ACCOUNT_STATUS_LABELS = {
  1: 'Pending',
  2: 'Active',
  3: 'Suspended',
  4: 'Deactivated',
};

export const ACADEMY_ACCOUNT_STATUS_LABELS = {
  1: 'Pending',
  2: 'Active',
  3: 'Suspended',
  4: 'Locked',
  5: 'Deactivated',
};

export const MEMBERSHIP_STATUS_LABELS = {
  1: 'Pending',
  2: 'Active',
  3: 'Suspended',
  4: 'Revoked',
};

export const ASSIGNMENT_STATUS_LABELS = {
  1: 'Pending',
  2: 'Active',
  3: 'Suspended',
  4: 'Revoked',
  5: 'Expired',
};

export const ROLE_STATUS_LABELS = {
  1: 'Active',
  2: 'Inactive',
};

export function resolveStatusLabel(status, kind = 'account', context = 'platform') {
  if (typeof status === 'string') {
    if (status === 'PendingActivation') return 'Pending';
    return status;
  }
  if (typeof status === 'number') {
    if (kind === 'role') return ROLE_STATUS_LABELS[status] || `Status ${status}`;
    if (kind === 'membership') return MEMBERSHIP_STATUS_LABELS[status] || `Status ${status}`;
    if (kind === 'assignment') return ASSIGNMENT_STATUS_LABELS[status] || `Status ${status}`;
    const map = context === 'academy' ? ACADEMY_ACCOUNT_STATUS_LABELS : ACCOUNT_STATUS_LABELS;
    return map[status] || `Status ${status}`;
  }
  return 'Unknown';
}

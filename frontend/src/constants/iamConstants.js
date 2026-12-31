export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5080';

export const IDENTITY_CONTEXTS = {
  platform: {
    key: 'platform',
    label: 'Platform IAM',
    shortLabel: 'Platform',
    tagline: 'Global governance, tenants & commercial plans',
    tone: 'indigo',
    passwordHint: 'Min 12 chars, upper, lower, digit & special character',
    userEntityLabel: 'Platform Operator',
  },
  tenant: {
    key: 'tenant',
    label: 'Tenant IAM',
    shortLabel: 'Tenant',
    tagline: 'Organization academies, branches, billing & quotas',
    tone: 'sky',
    passwordHint: 'Min 10 chars, upper, lower, digit & special character',
    userEntityLabel: 'Tenant Account',
  },
  academy: {
    key: 'academy',
    label: 'Academy IAM',
    shortLabel: 'Academy',
    tagline: 'People, courses, cohorts, enrollments & classroom',
    tone: 'teal',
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

// ==================== 1-BASED IAM STATUS ENUMS ====================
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

// ==================== TENANCY & BILLING ENUMS ====================
export const TENANT_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };
export const ACADEMY_STATUS = { 0: 'Provisioning', 1: 'Active', 2: 'Suspended', 3: 'Archived' };
export const BRANCH_STATUS = { 1: 'Active', 2: 'Suspended', 3: 'Archived' };
export const SUBSCRIPTION_STATUS = {
  1: 'Trialing',
  2: 'Active',
  3: 'Past Due',
  4: 'Cancelled',
  5: 'Expired',
};
export const INVOICE_STATUS = { 1: 'Unpaid', 2: 'Paid', 3: 'Voided' };
export const BILLING_INTERVAL = { 1: 'Monthly', 2: 'Yearly' };

// ==================== LMS MODULE ENUMS ====================
export const PERSON_STATUS = { 1: 'Active', 2: 'Archived' };

export const COURSE_DIFFICULTY = {
  0: 'Beginner',
  1: 'Intermediate',
  2: 'Advanced',
  3: 'All Levels',
};

export const COURSE_STATUS = {
  0: 'Draft',
  1: 'Published',
  2: 'Archived',
};

export const COURSE_VERSION_STATUS = {
  0: 'Draft',
  1: 'Published',
  2: 'Archived',
};

export const COURSE_VISIBILITY = {
  0: 'Public',
  1: 'Private',
  2: 'Unlisted',
};

export const CONTENT_BLOCK_TYPE = {
  0: 'Rich Text',
  1: 'Video',
  2: 'Document',
  3: 'External Link',
  4: 'Downloadable Asset',
};

export const BRANCH_AVAILABILITY_STATUS = {
  0: 'Pending Approval',
  1: 'Approved',
  2: 'Rejected',
  3: 'Revoked',
};

export const OFFERING_DELIVERY_MODE = {
  0: 'Self-Paced',
  1: 'Live Online',
  2: 'In-Person',
  3: 'Hybrid',
};

export const OFFERING_STATUS = {
  0: 'Draft',
  1: 'Published',
  2: 'Closed',
  3: 'Archived',
};

export const ENROLLMENT_STATUS = {
  0: 'Active',
  1: 'Completed',
  2: 'Withdrawn',
};

export const LESSON_PROGRESS_STATUS = {
  0: 'Not Started',
  1: 'In Progress',
  2: 'Completed',
};

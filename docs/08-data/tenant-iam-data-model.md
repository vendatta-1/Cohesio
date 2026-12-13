# Tenant Administration IAM — Data Model

**Document ID:** COH-DATA-TENANT-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Bounded Context:** Tenant Administration IAM  
**Database:** Cohesio Control Plane  
**Persistence:** Relational Database  
**Identity Framework:** ASP.NET Core Identity

---

## 1. Purpose

This document defines the persistence model for Tenant Administration IAM.

It specifies:

- Tenant IAM Identity persistence.
- Tenant account and membership records.
- Tenant roles and permissions.
- Scoped role assignments.
- Authorization delegation.
- Tenant administrator invitations.
- Academy provisioning requests.
- Academy administrator invitation requests.
- Tenant administrative security policies.
- Audit records.
- Idempotency records.
- Outbox and inbox persistence.
- Constraints, indexes, and concurrency requirements.

The model translates the Tenant IAM domain into a relational persistence design without making the database schema the domain model.

## 2. Database Ownership and Boundaries

Tenant Administration IAM persists its data in the Control Plane database.

Its tables belong to the Tenant IAM persistence boundary.

The initial deployment may share a database server with other Control Plane modules, but each module owns its tables and migrations.

### 2.1 Identity Separation

Tenant IAM uses an independent ASP.NET Core Identity configuration.

It must not share its Identity user store with Platform IAM.

Academy IAM uses separate Identity persistence inside each Academy database.

The following boundaries are mandatory:

| Identity context | Persistence owner | Database location |
|---|---|---|
| Platform IAM | Platform IAM | Control Plane |
| Tenant IAM | Tenant IAM | Control Plane |
| Academy IAM | Academy IAM | Individual Academy DB |

Physical database-server sharing does not imply a shared Identity user store.

### 2.2 Suggested Schema

Use a dedicated relational schema:

`tenant_iam`

ASP.NET Core Identity tables may use a dedicated schema or a distinct table prefix, provided that migrations, table ownership, and Identity configuration remain isolated.

Suggested table naming:

- `tenant_iam.accounts`
- `tenant_iam.memberships`
- `tenant_iam.roles`
- `tenant_iam.permissions`
- `tenant_iam.role_permissions`
- `tenant_iam.role_assignments`

Identity tables should use a clearly distinguishable prefix such as:

- `tenant_iam.identity_users`
- `tenant_iam.identity_roles`
- `tenant_iam.identity_user_roles`
- `tenant_iam.identity_user_claims`
- `tenant_iam.identity_user_logins`
- `tenant_iam.identity_user_tokens`
- `tenant_iam.identity_role_claims`

Exact physical names may follow the chosen EF Core naming conventions.

## 3. General Data Conventions

### 3.1 Primary Keys

Use opaque identifiers for domain entities.

Recommended application-level identifier:

- UUID / GUID.

Identifiers must not encode Tenant identity, role meaning, or business status.

### 3.2 Timestamps

Persist timestamps in UTC.

Use timezone-aware database types where supported.

Common fields:

- `created_at`
- `updated_at`
- `created_by`
- `updated_by`

Not every table requires every field. Immutable records may require only creation metadata.

### 3.3 Lifecycle Fields

Lifecycle-managed entities should persist an explicit status.

Do not infer lifecycle from nullable timestamps alone.

Examples:

- Account status.
- Membership status.
- Role status.
- Assignment status.
- Delegation status.
- Invitation status.
- Provisioning request status.

### 3.4 Concurrency

Mutable aggregate roots should have a concurrency token.

A numeric version column is suitable:

`version BIGINT NOT NULL`

The application must compare the expected version during state-changing operations.

A stale update must not overwrite a newer state.

### 3.5 Deletion

Administrative records must not be physically deleted through ordinary application workflows.

Use lifecycle transitions, revocation, archival, or retention-controlled deletion.

Historical assignments and audit records must remain available according to retention policy.

## 4. ASP.NET Core Identity Persistence

### 4.1 Tenant Identity User

The Tenant IAM Identity user is the authentication identity for a TenantAccount.

Suggested Identity user fields:

| Field | Purpose |
|---|---|
| `id` | Identity user identifier |
| `user_name` | Login identifier |
| `normalized_user_name` | Normalized login identifier |
| `email` | Authentication email |
| `normalized_email` | Normalized email |
| `email_confirmed` | Email ownership verification |
| `password_hash` | Password hash |
| `security_stamp` | Security invalidation |
| `concurrency_stamp` | Identity concurrency |
| `phone_number` | Optional phone |
| `phone_number_confirmed` | Phone verification |
| `two_factor_enabled` | MFA state |
| `lockout_end` | Lockout expiry |
| `lockout_enabled` | Lockout policy |
| `access_failed_count` | Failed authentication counter |

Additional custom Identity fields should be added only when required by authentication behavior.

### 4.2 Identity Tables

The initial Identity configuration requires the appropriate ASP.NET Core Identity persistence tables:

- Users.
- Roles.
- User-role relationships.
- User claims.
- Role claims.
- External logins.
- Authentication tokens.

Tenant IAM's domain roles and permissions are not automatically equivalent to ASP.NET Core Identity roles.

ASP.NET Core Identity manages authentication and account infrastructure. Tenant IAM domain authorization remains authoritative for Tenant membership, role assignment, scope, and permission decisions.

### 4.3 Identity-to-Domain Association

`tenant_iam.accounts.identity_user_id` references the Tenant IAM Identity user.

The relationship is one-to-one.

The association must not expose Identity credentials to other modules.

No foreign key may connect Tenant IAM Identity users to Platform IAM or Academy IAM Identity users.

## 5. Tenant Account

Table:

`tenant_iam.accounts`

Purpose:

Represents a Tenant IAM administrative account.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `identity_user_id` | UUID/string | NOT NULL, UNIQUE |
| `display_name` | VARCHAR | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Constraints:

- One domain account maps to exactly one Tenant IAM Identity user.
- An Identity user maps to at most one TenantAccount.
- Account status is independent of TenantMembership status.
- Suspending an account does not delete or automatically revoke its memberships.
- Account deactivation does not automatically delete Identity history.
- An account may have no memberships during invitation or onboarding.

Suggested statuses:

- PendingActivation.
- Active.
- Suspended.
- Deactivated.

Indexes:

- Unique index on `identity_user_id`.
- Index on `status`.
- Index on `created_at`.

## 6. Tenant Membership

Table:

`tenant_iam.memberships`

Purpose:

Associates a TenantAccount with a Tenant.

The membership is the boundary through which an account participates in Tenant administration.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `account_id` | UUID | NOT NULL, FK accounts |
| `status` | VARCHAR | NOT NULL |
| `joined_at` | TIMESTAMPTZ | NULL |
| `suspended_at` | TIMESTAMPTZ | NULL |
| `revoked_at` | TIMESTAMPTZ | NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Constraints:

- A membership belongs to exactly one Tenant.
- A membership belongs to exactly one TenantAccount.
- A membership cannot reference an account that does not exist.
- Membership lifecycle is independent of account lifecycle.
- A revoked membership cannot be reactivated without an explicit supported workflow.
- An account must have an Active account status and an Active membership to perform normal Tenant administrative operations.

### 6.1 Tenant Membership Uniqueness

The initial model allows one membership per account per Tenant.

Recommended unique constraint:

`UNIQUE (tenant_id, account_id)`

This prevents duplicate concurrent membership creation.

The possibility of multiple memberships for one account across different Tenants remains provisional and requires an explicit product decision.

### 6.2 External Tenant Reference

`tenant_id` references Tenancy-owned data.

It is not a foreign key to a Tenant IAM-owned table.

Tenant IAM validates Tenant existence and lifecycle through the Tenancy integration contract.

Indexes:

- Unique `(tenant_id, account_id)`.
- `(account_id, status)`.
- `(tenant_id, status)`.
- `(tenant_id, created_at)`.

## 7. Tenant Roles

Table:

`tenant_iam.roles`

Purpose:

Represents assignable Tenant IAM authorization roles.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `code` | VARCHAR | NOT NULL, UNIQUE |
| `name` | VARCHAR | NOT NULL |
| `description` | VARCHAR | NULL |
| `is_system_role` | BOOLEAN | NOT NULL |
| `is_assignable` | BOOLEAN | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Examples of built-in roles:

- tenant_administrator.
- tenant_security_administrator.
- tenant_user_administrator.
- tenant_billing_administrator.
- academy_administrator_coordinator.
- tenant_auditor.

System roles are provisioned through controlled migrations or application initialization.

Custom roles remain a future capability unless explicitly approved.

### 7.1 Protected Ownership

Tenant ownership is not represented as an ordinary assignable role.

The protected ownership concept must not be creatable through normal role-assignment APIs.

Do not seed a normal assignable `tenant_owner` role merely to represent ownership.

Ownership representation and transfer remain a separate domain decision.

The persistence design must support protected ownership invariants without allowing arbitrary role assignment to create ownership.

## 8. Tenant Permissions

Table:

`tenant_iam.permissions`

Purpose:

Defines the stable permission catalog.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `code` | VARCHAR | NOT NULL, UNIQUE |
| `description` | VARCHAR | NOT NULL |
| `category` | VARCHAR | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |

Permission examples:

- `tenant.profile.read`
- `tenant.profile.update`
- `tenant.memberships.read`
- `tenant.memberships.invite`
- `tenant.memberships.activate`
- `tenant.memberships.suspend`
- `tenant.memberships.revoke`
- `tenant.roles.read`
- `tenant.roles.assign`
- `tenant.roles.revoke`
- `tenant.delegations.read`
- `tenant.delegations.create`
- `tenant.delegations.revoke`
- `tenant.academies.read`
- `tenant.academies.provision`
- `tenant.academies.administrators.read`
- `tenant.academies.administrators.invite`
- `tenant.billing.read`
- `tenant.billing.manage`
- `tenant.security.read`
- `tenant.security.manage`
- `tenant.security.sessions.read`
- `tenant.security.sessions.revoke`
- `tenant.audit.read`
- `tenant.audit.export`

The permission catalog is versioned through application migrations.

Permission identifiers and codes must remain stable after publication.

## 9. Role Permission Mapping

Table:

`tenant_iam.role_permissions`

Purpose:

Associates permissions with Tenant roles.

| Column | Type | Constraints |
|---|---|---|
| `role_id` | UUID | PK part, FK roles |
| `permission_id` | UUID | PK part, FK permissions |
| `created_at` | TIMESTAMPTZ | NOT NULL |

Primary key:

`(role_id, permission_id)`

Rules:

- A role may contain multiple permissions.
- A permission may belong to multiple roles.
- Role-permission changes must be audited.
- Inactive permissions cannot be granted through normal authorization.
- Protected ownership capabilities cannot be added to ordinary roles.

The initial role-to-permission mapping is seeded from the Tenant IAM Authorization Catalog.

## 10. Tenant Role Assignments

Table:

`tenant_iam.role_assignments`

Purpose:

Represents an authorization role assigned to a TenantMembership within a defined scope.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `membership_id` | UUID | NOT NULL, FK memberships |
| `role_id` | UUID | NOT NULL, FK roles |
| `scope_type` | VARCHAR | NOT NULL |
| `scope_id` | UUID | NULL |
| `status` | VARCHAR | NOT NULL |
| `effective_from` | TIMESTAMPTZ | NOT NULL |
| `expires_at` | TIMESTAMPTZ | NULL |
| `assigned_by_membership_id` | UUID | NULL, FK memberships |
| `delegation_id` | UUID | NULL |
| `reason` | VARCHAR | NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Initial supported scopes:

- Tenant.
- Academy.
- Resource.

Branch scope is deferred.

### 10.1 Scope Rules

For Tenant scope:

- `scope_type = Tenant`.
- `scope_id` identifies the resolved Tenant.

For Academy scope:

- `scope_type = Academy`.
- `scope_id` identifies the Academy.
- The application validates Academy ownership through Tenancy.

For Resource scope:

- `scope_type = Resource`.
- `scope_id` identifies the target resource.
- The owning module validates resource-level authorization.

A null `scope_id` must not implicitly mean global access.

### 10.2 Assignment Constraints

- Assignment must belong to a membership.
- Role must be active and assignable.
- Assignment must remain within the Tenant context.
- The assigner must possess sufficient delegation authority.
- Assignment expiry must be enforced at authorization time.
- Revocation preserves historical assignment data.
- Protected ownership cannot be created through this table.

### 10.3 Assignment Indexes

- `(membership_id, status)`.
- `(role_id, status)`.
- `(scope_type, scope_id)`.
- `(membership_id, effective_from, expires_at)`.
- `(delegation_id)` where applicable.

The application must avoid assuming that a unique membership-role-scope combination can never have historical assignments.

Historical and current assignments must coexist.

## 11. Authorization Delegations

Table:

`tenant_iam.delegations`

Purpose:

Represents explicit authority delegated by one Tenant membership to another.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `delegator_membership_id` | UUID | NOT NULL, FK memberships |
| `delegate_membership_id` | UUID | NOT NULL, FK memberships |
| `scope_type` | VARCHAR | NOT NULL |
| `scope_id` | UUID | NULL |
| `status` | VARCHAR | NOT NULL |
| `effective_from` | TIMESTAMPTZ | NOT NULL |
| `expires_at` | TIMESTAMPTZ | NOT NULL |
| `reason` | VARCHAR | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Constraints:

- Delegator and delegate belong to the same resolved Tenant.
- Delegator cannot delegate authority they do not possess.
- Delegation cannot exceed delegator scope.
- Delegation must have a bounded effective period.
- Delegation cannot grant protected ownership.
- Suspended or revoked delegations cannot authorize new assignments.

### 11.1 Delegated Role Mapping

Table:

`tenant_iam.delegation_roles`

| Column | Type | Constraints |
|---|---|---|
| `delegation_id` | UUID | PK part, FK delegations |
| `role_id` | UUID | PK part, FK roles |

Primary key:

`(delegation_id, role_id)`

The application validates each role against the delegator's current authority when creating and using a delegation.

### 11.2 Assignment Reference

`role_assignments.delegation_id` may reference the delegation used to authorize an assignment.

This reference is nullable because assignments may be made using direct administrative authority.

If persisted as a foreign key, both tables must belong to the same Tenant IAM persistence boundary.

Revoking a delegation does not automatically revoke assignments already created under it.

## 12. Tenant Administrator Invitations

Table:

`tenant_iam.invitations`

Purpose:

Represents an invitation to join a Tenant as an administrative member.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `email` | VARCHAR | NOT NULL |
| `normalized_email` | VARCHAR | NOT NULL |
| `display_name` | VARCHAR | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `token_hash` | VARCHAR | NOT NULL |
| `expires_at` | TIMESTAMPTZ | NOT NULL |
| `accepted_at` | TIMESTAMPTZ | NULL |
| `revoked_at` | TIMESTAMPTZ | NULL |
| `created_by_membership_id` | UUID | NOT NULL, FK memberships |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Rules:

- Only a token hash or protected token representation is persisted.
- Raw invitation tokens are never stored.
- Tokens are single-use.
- Tokens expire.
- Accepted invitations cannot be accepted again.
- Revoked invitations cannot be accepted.
- Invitation email is not proof of account ownership.
- Public workflows must not disclose account existence.

### 12.1 Invitation Initial Role Assignments

Table:

`tenant_iam.invitation_role_assignments`

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `invitation_id` | UUID | NOT NULL, FK invitations |
| `role_id` | UUID | NOT NULL, FK roles |
| `scope_type` | VARCHAR | NOT NULL |
| `scope_id` | UUID | NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |

Initial assignments are validated again at acceptance time.

An invitation must not preserve authority that the inviter no longer possesses.

### 12.2 Invitation Indexes

- `(tenant_id, status)`.
- `(normalized_email, tenant_id)`.
- `(expires_at, status)`.
- Unique `token_hash`.

A filtered unique index may enforce at most one pending invitation for the same normalized email and Tenant, depending on database capabilities.

Resending an invitation must follow an explicit lifecycle operation rather than creating ambiguous active tokens.

## 13. Academy Provisioning Requests

Table:

`tenant_iam.academy_provisioning_requests`

Purpose:

Tracks Tenant IAM requests to create an Academy through Tenancy.

Tenant IAM does not own the resulting Academy.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `academy_id` | UUID | NULL |
| `requested_name` | VARCHAR | NOT NULL |
| `requested_slug` | VARCHAR | NOT NULL |
| `requested_primary_domain` | VARCHAR | NULL |
| `status` | VARCHAR | NOT NULL |
| `idempotency_key` | VARCHAR | NOT NULL |
| `request_fingerprint` | VARCHAR | NOT NULL |
| `failure_code` | VARCHAR | NULL |
| `safe_failure_message` | VARCHAR | NULL |
| `submitted_at` | TIMESTAMPTZ | NULL |
| `completed_at` | TIMESTAMPTZ | NULL |
| `created_by_membership_id` | UUID | NOT NULL, FK memberships |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Constraints:

- Tenant ownership is validated through Tenancy.
- Academy ID is populated only after an authoritative result.
- Tenant IAM does not create Academy database records.
- Request processing is asynchronous and idempotent.
- Unknown outcomes must be reconciled before retrying a potentially duplicate operation.
- Failure messages must not expose infrastructure secrets.

Indexes:

- `(tenant_id, status)`.
- `(academy_id)`.
- Unique `(tenant_id, idempotency_key)`.

## 14. Academy Administrator Invitation Requests

Table:

`tenant_iam.academy_admin_invitation_requests`

Purpose:

Tracks requests sent from Tenant IAM to the target Academy IAM.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `academy_id` | UUID | NOT NULL |
| `email` | VARCHAR | NOT NULL |
| `display_name` | VARCHAR | NOT NULL |
| `requested_role_code` | VARCHAR | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `external_request_id` | VARCHAR | NULL |
| `idempotency_key` | VARCHAR | NOT NULL |
| `request_fingerprint` | VARCHAR | NOT NULL |
| `failure_code` | VARCHAR | NULL |
| `safe_failure_message` | VARCHAR | NULL |
| `created_by_membership_id` | UUID | NOT NULL, FK memberships |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `updated_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Rules:

- Academy must belong to the resolved Tenant.
- Academy IAM owns the actual invitation and account creation.
- Requested role is a request, not a guaranteed assignment.
- Academy IAM validates its own role policy.
- Tenant IAM stores no Academy credentials or invitation tokens.
- External request identifiers are correlation references, not authorization credentials.

Indexes:

- `(tenant_id, academy_id, status)`.
- `(external_request_id)`.
- Unique `(tenant_id, idempotency_key)`.

## 15. Tenant Administrative Security Policy

Table:

`tenant_iam.security_policies`

Purpose:

Stores Tenant-specific administrative security settings.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `require_mfa` | BOOLEAN | NOT NULL |
| `session_lifetime_minutes` | INTEGER | NOT NULL |
| `maximum_concurrent_sessions` | INTEGER | NOT NULL |
| `status` | VARCHAR | NOT NULL |
| `effective_from` | TIMESTAMPTZ | NOT NULL |
| `superseded_at` | TIMESTAMPTZ | NULL |
| `created_by_membership_id` | UUID | NOT NULL, FK memberships |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `version` | BIGINT | NOT NULL |

Rules:

- Tenant settings cannot weaken mandatory platform security controls.
- A policy change is audited.
- Effective policy resolution combines platform minimums with Tenant-specific restrictions.
- Historical policies are retained according to audit and retention requirements.

A filtered unique index should enforce one active policy per Tenant.

## 16. Tenant Administrative Sessions

Session persistence depends on the selected ASP.NET Core Identity authentication model.

If server-managed sessions are required, use a dedicated Tenant IAM session table.

Suggested table:

`tenant_iam.sessions`

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `account_id` | UUID | NOT NULL, FK accounts |
| `membership_id` | UUID | NULL, FK memberships |
| `session_reference_hash` | VARCHAR | NOT NULL, UNIQUE |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `last_seen_at` | TIMESTAMPTZ | NOT NULL |
| `expires_at` | TIMESTAMPTZ | NOT NULL |
| `revoked_at` | TIMESTAMPTZ | NULL |
| `revocation_reason` | VARCHAR | NULL |
| `device_summary` | VARCHAR | NULL |
| `ip_address_hash` | VARCHAR | NULL |

Do not store raw session tokens or refresh tokens in this table.

Session persistence and revocation must align with the selected authentication implementation.

If the Identity configuration uses a different session model, this table may be replaced by an equivalent dedicated session store.

## 17. Audit Records

Table:

`tenant_iam.audit_records`

Purpose:

Provides Tenant-scoped administrative audit history.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NOT NULL |
| `actor_account_id` | UUID | NULL |
| `actor_membership_id` | UUID | NULL |
| `action` | VARCHAR | NOT NULL |
| `resource_type` | VARCHAR | NOT NULL |
| `resource_id` | UUID | NULL |
| `result` | VARCHAR | NOT NULL |
| `reason` | VARCHAR | NULL |
| `correlation_id` | VARCHAR | NOT NULL |
| `occurred_at` | TIMESTAMPTZ | NOT NULL |
| `metadata` | JSON/JSONB | NULL |

Rules:

- Audit records are append-only from ordinary application workflows.
- The application must not permit arbitrary update or deletion.
- Sensitive values must not be included in metadata.
- Metadata must follow a strict allowlist.
- Audit access is permission-controlled.
- Audit retention and archival follow an explicit policy.

Indexes:

- `(tenant_id, occurred_at)`.
- `(tenant_id, actor_membership_id, occurred_at)`.
- `(tenant_id, action, occurred_at)`.
- `(tenant_id, resource_type, resource_id)`.
- `(correlation_id)`.

For high-volume audit data, partitioning by time may be introduced when justified.

## 18. Idempotency Records

Table:

`tenant_iam.idempotency_records`

Purpose:

Makes retried state-changing requests safe.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `tenant_id` | UUID | NULL |
| `account_id` | UUID | NOT NULL |
| `operation` | VARCHAR | NOT NULL |
| `idempotency_key` | VARCHAR | NOT NULL |
| `request_fingerprint` | VARCHAR | NOT NULL |
| `response_status` | INTEGER | NULL |
| `response_reference` | VARCHAR | NULL |
| `processing_status` | VARCHAR | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `completed_at` | TIMESTAMPTZ | NULL |
| `expires_at` | TIMESTAMPTZ | NOT NULL |

Unique constraint:

`UNIQUE (account_id, operation, idempotency_key)`

Rules:

- Identical repeated requests return the original operation result.
- Reusing a key with a different request fingerprint returns a conflict.
- Concurrent requests cannot execute the same operation twice.
- Sensitive response bodies and secrets must not be stored unnecessarily.
- Retention must be longer than the supported retry window.

For endpoints without a Tenant context, `tenant_id` may be null.

## 19. Outbox and Inbox

### 19.1 Outbox

Table:

`tenant_iam.outbox_messages`

Purpose:

Persists integration messages atomically with local state changes.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `message_type` | VARCHAR | NOT NULL |
| `aggregate_type` | VARCHAR | NOT NULL |
| `aggregate_id` | UUID | NOT NULL |
| `payload` | JSON/JSONB | NOT NULL |
| `occurred_at` | TIMESTAMPTZ | NOT NULL |
| `created_at` | TIMESTAMPTZ | NOT NULL |
| `published_at` | TIMESTAMPTZ | NULL |
| `attempt_count` | INTEGER | NOT NULL |
| `next_attempt_at` | TIMESTAMPTZ | NULL |
| `last_error_code` | VARCHAR | NULL |
| `status` | VARCHAR | NOT NULL |

Outbox messages must be committed in the same local transaction as the state change they represent.

### 19.2 Inbox

Table:

`tenant_iam.inbox_messages`

Purpose:

Prevents duplicate processing of incoming integration messages.

| Column | Type | Constraints |
|---|---|---|
| `id` | UUID | PK |
| `source` | VARCHAR | NOT NULL |
| `external_message_id` | VARCHAR | NOT NULL |
| `message_type` | VARCHAR | NOT NULL |
| `received_at` | TIMESTAMPTZ | NOT NULL |
| `processed_at` | TIMESTAMPTZ | NULL |
| `status` | VARCHAR | NOT NULL |
| `failure_code` | VARCHAR | NULL |
| `payload_fingerprint` | VARCHAR | NOT NULL |

Unique constraint:

`UNIQUE (source, external_message_id)`

The inbox consumer must validate message authenticity and schema before applying business changes.

### 19.3 Integration Payload Security

Integration messages must not contain:

- Passwords.
- Password hashes.
- MFA secrets.
- Refresh tokens.
- Raw invitation tokens.
- Recovery codes.
- Database credentials.

Payloads must carry only the minimum information required by the receiving module.

## 20. External References and Foreign Keys

Tenant IAM owns foreign keys only to its own persistence tables.

Internal foreign keys may include:

- Accounts → Tenant Identity users.
- Memberships → Accounts.
- Role assignments → Memberships and Roles.
- Role permissions → Roles and Permissions.
- Delegations → Memberships.
- Delegation roles → Delegations and Roles.
- Invitations → Memberships.
- Invitation role assignments → Invitations and Roles.
- Security policies → Memberships.
- Sessions → Accounts and optional Memberships.
- Audit records → optional local actor references.

External references must not create cross-module foreign keys:

- Tenant IDs belong to Tenancy.
- Academy IDs belong to Tenancy.
- Subscription IDs belong to Subscription/Billing.
- Academy Identity IDs belong to Academy IAM.

External references are validated through integration contracts and reconciled where necessary.

## 21. Transaction Boundaries

### 21.1 Local Transactions

The following operations should use a local database transaction:

- Account and membership creation during invitation acceptance.
- Membership lifecycle changes and associated audit/outbox records.
- Role assignment and its audit/outbox records.
- Delegation creation or revocation and its audit records.
- Security policy changes and audit records.
- Provisioning request creation and its outbox message.
- Academy administrator invitation request creation and its outbox message.

### 21.2 Cross-Module Operations

Do not use distributed ACID transactions.

For example, Academy provisioning follows:

1. Tenant IAM validates its local authorization.
2. Tenant IAM validates relevant Tenant and subscription state through owning module contracts.
3. Tenant IAM stores a provisioning request and outbox message.
4. Tenancy receives and processes the request idempotently.
5. Tenancy returns an authoritative result.
6. Tenant IAM updates the request through an idempotent integration handler.
7. Reconciliation resolves uncertain or missing outcomes.

The same pattern applies to Academy administrator invitation requests.

## 22. Data Integrity and Operational Constraints

The implementation must enforce:

- Unique Identity-to-account association.
- Unique membership per account and Tenant.
- Unique permission codes.
- Unique role codes.
- Valid role-permission mappings.
- Valid assignment membership and role references.
- Valid delegation membership references.
- Valid invitation token hashes.
- Single-use invitation acceptance.
- Unique idempotency keys within their defined operation scope.
- Unique inbox message identities.
- One active security policy per Tenant.
- Optimistic concurrency on mutable aggregate roots.
- Protected ownership invariants.

Application validation is required even where database constraints exist.

Database constraints are the final integrity boundary, not a replacement for domain rules.

## 23. Indexing and Query Strategy

Indexes should support the most frequent access patterns:

- Resolve TenantAccount from Identity user ID.
- Resolve memberships by account and Tenant.
- Resolve active membership within a Tenant.
- Load role assignments for a membership.
- Load permissions for assigned roles.
- Validate delegation and effective periods.
- Find pending invitations by Tenant and email.
- Find provisioning requests by Tenant and status.
- Query audit records by Tenant and time.
- Find unpublished outbox messages.
- Find unprocessed inbox messages.
- Resolve idempotency records.

Do not introduce speculative indexes for every possible filter.

Review actual query plans and workload after implementation.

## 24. Data Privacy and Retention

Tenant IAM must minimize stored personal data.

The database must not duplicate academic user profiles or Academy credentials.

Email addresses and display names are retained only for required administrative and invitation workflows.

Retention requirements must distinguish:

- Active administrative records.
- Revoked memberships.
- Expired invitations.
- Authentication and session metadata.
- Audit records.
- Outbox and inbox records.
- Idempotency records.
- Security incident evidence.

Retention and privacy erasure policies require a separate approved policy.

Physical deletion must be controlled and must not violate audit, legal, or security requirements.

## 25. Migration Strategy

Tenant IAM owns its EF Core migrations.

The migration boundary must include:

- Tenant IAM domain tables.
- Tenant IAM Identity tables.
- Tenant IAM indexes and constraints.
- Seeded system roles.
- Seeded permissions.
- Seeded role-permission mappings.

Migration rules:

1. Do not modify Platform IAM tables through Tenant IAM migrations.
2. Do not modify Academy database schemas through Control Plane migrations.
3. Do not introduce cross-module foreign keys.
4. Use backward-compatible migrations when application versions may overlap.
5. Make permission catalog updates deterministic and repeatable.
6. Preserve historical records during schema evolution.
7. Avoid destructive migrations without an explicit data migration plan.

## 26. Open Decisions

The following decisions remain open:

1. Whether one Tenant IAM account may belong to multiple Tenants.
2. Final Tenant ownership persistence model.
3. Whether Tenant Owner is represented by a separate ownership aggregate.
4. Whether custom Tenant roles are required initially.
5. Whether multiple active role assignments with identical role and scope are allowed.
6. Exact database provider and column mappings.
7. Exact Identity schema naming strategy.
8. Session and refresh-token persistence model.
9. Audit partitioning and retention.
10. Invitation resend and expiration policy.
11. Idempotency record retention.
12. Privacy erasure and legal retention.
13. Whether security policy history requires a dedicated immutable revision table.

## 27. Acceptance Criteria

The data model is acceptable when:

- Tenant IAM Identity persistence is independent from Platform IAM and Academy IAM.
- TenantAccount and TenantMembership are distinct.
- Tenant role assignments support explicit scopes and effective periods.
- Delegation is persisted independently from role assignment.
- Protected ownership cannot be created through ordinary role assignment.
- Invitations store only protected token representations.
- Academy provisioning and invitation requests remain integration records.
- Tenant IAM has no Academy credential or database ownership.
- External module references do not introduce cross-module foreign keys.
- Audit, idempotency, outbox, and inbox persistence are defined.
- Local transaction boundaries are explicit.
- Unresolved product decisions remain visible rather than silently becoming assumptions.

---

**End of Document**

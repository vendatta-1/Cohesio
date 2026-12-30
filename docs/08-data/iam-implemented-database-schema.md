# Cohesio IAM — Implemented Database Schema & Relationships

**Document ID:** COH-DATA-IAM-IMPLEMENTED  
**Version:** 1.5  
**Status:** Under Review  
**Date:** 2026-12-30  
**System:** Cohesio  
**Migrations Covered:**
- `20261229164538_InitialPlatformIam` + `20261230093414_AddPlatformOutboxInboxAndIdempotency` (`PlatformIamDbContext`)
- `20261229164544_InitialTenantIam` + `20261230093421_AddTenantOutboxInboxAndIdempotency` (`TenantIamDbContext`)
- `20261229164550_InitialAcademyIam` + `20261230093428_AddAcademyOutboxInboxAndIdempotency` (`AcademyIamDbContext`)

**Related Specs & Decisions:**
- [Platform IAM Data Model (Design)](platform-iam-data-model.md)
- [Tenant IAM Data Model (Design)](tenant-iam-data-model.md)
- [Academy IAM Data Model (Design)](academy-iam-data-model.md)
- [ADR-0013: Independent Academy Databases](../03-architecture/decisions/ADR-0013-independent-academy-databases.md)
- [ADR-0023: Single IAM Module with Three Independent Identity Contexts](../03-architecture/decisions/ADR-0023-iam-single-module-three-identity-contexts.md)
- [ADR-0024: Isolated ASP.NET Core Identity Stores & Context-Bound JWT](../03-architecture/decisions/ADR-0024-iam-isolated-identity-and-jwt-authentication.md)
- [ADR-0025: Academy Role-Assignment Membership Subject & Branch Scope](../03-architecture/decisions/ADR-0025-academy-role-assignment-membership-subject-and-branch-scope.md)

---

## 1. Purpose & Relationship Modeling Strategy

This document records the **exact PostgreSQL database schemas, tables, columns, physical foreign keys, logical DDD aggregate relationships, and indexes** produced by the implemented EF Core migrations (snake_case via `EFCore.NamingConventions`).

### Physical Foreign Keys vs. DDD Aggregate-by-ID References

Cohesio deliberately uses **two relationship layers** consistent with Domain-Driven Design and Modular Monolith isolation:

1. **Physical PostgreSQL Foreign Keys (`ON DELETE CASCADE`):** Used strictly **inside an Aggregate or Identity persistence unit** (parent → owned child entity):
   - `identity_user_claims.user_id` → `identity_users.id`
   - `identity_user_logins.user_id` → `identity_users.id`
   - `identity_user_tokens.user_id` → `identity_users.id`
   - `platform_role_permissions.role_id` → `platform_roles.id`
   - `tenant_iam.role_permissions.role_id` → `tenant_iam.roles.id`
   - `academy_iam.role_permissions.academy_role_id` → `academy_iam.roles.id`
2. **Logical Aggregate-by-ID References (Indexed UUIDs, No Cross-Aggregate Cascading Deletes):** Used **between separate Aggregate Roots** (and across module boundaries like `tenant_id`, `academy_id`, `branch_id`). Lifecycle integrity and fail-closed checks are enforced in Domain & Application handlers, ensuring historical audit, revocation, and delegation records are never silently destroyed by cascade deletes.
3. **Standard Owned Audit Columns:** Every domain Aggregate Root table embeds 10 standard UTC audit columns via `ConfigureAuditMetadata`:
   - `created_at_utc`, `created_by_actor_id`, `created_by_actor_type`, `created_by_identity_context`, `created_by_context_id`
   - `modified_at_utc`, `modified_by_actor_id`, `modified_by_actor_type`, `modified_by_identity_context`, `modified_by_context_id`
4. **No `AspNetRoles` Tables:** All three `DbContext`s inherit `IdentityUserContext<TUser, Guid>` so ASP.NET Core Identity manages credentials, lockouts, TOTP, and external logins while Cohesio Domain exclusively owns scoped RBAC roles, assignments, and delegations.

---

## 2. Database & Schema Topology

| Database (Local Dev) | PostgreSQL Schema | DbContext | Migration History Table | Table Count |
|---|---|---|---|---|
| `cohesio_control_plane` | `platform_iam` | `PlatformIamDbContext` | `platform_iam.__ef_migrations_history` | 16 |
| `cohesio_control_plane` | `tenant_iam` | `TenantIamDbContext` | `tenant_iam.__ef_migrations_history` | 17 |
| `cohesio_academy_dev` *(1 DB per Academy)* | `academy_iam` | `AcademyIamDbContext` | `academy_iam.__ef_migrations_history` | 17 |

### Per-Schema Messaging & Idempotency Tables (`v1.5`, Present in All 3 Schemas)

Each IAM schema (`platform_iam`, `tenant_iam`, `academy_iam`) independently owns these three infrastructure reliability tables (via `ConfigureOutboxAndInbox(Schema)` and `ConfigureIdempotencyRecords(Schema)`):

| Table | Primary Key | Key Constraints & Indexes | Purpose |
|---|---|---|---|
| `outbox_messages` | `id` (`uuid`) | `IX(status, next_attempt_at_utc)`, `IX(status, lease_expires_at_utc)`, `IX(created_at_utc)` | Atomic local Outbox for integration events & transactional auth emails (`iam.auth.notification.v1`) with lease recovery, retries, and dead-lettering. |
| `inbox_messages` | `id` (`uuid`) | `UNIQUE(consumer_name, message_id)`, `IX(status)` | Consumer-side idempotency deduplication under at-least-once delivery. |
| `idempotency_records` | `id` (`uuid`) | `UNIQUE(key, scope, scope_id, operation_name)`, `IX(expires_at_utc)` | Retry-safe HTTP `Idempotency-Key` response replay & SHA-256 request-hash conflict detection. |

---

## 3. Platform IAM Schema (`platform_iam` in `cohesio_control_plane`)

### 3.1 Entity-Relationship Diagram

```mermaid
erDiagram
    identity_users ||--o{ identity_user_claims : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_logins : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_tokens : "FK CASCADE (user_id)"
    identity_users ||--|| platform_operators : "1:1 UNIQUE (identity_user_id)"

    platform_operators ||--o{ auth_sessions : "1:N (platform_operator_id)"
    auth_sessions ||--o| auth_sessions : "rotation (replaced_by_session_id)"
    platform_operators ||--o{ mfa_challenges : "1:N (platform_operator_id)"
    platform_operators ||--o{ password_reset_tokens : "1:N (platform_operator_id)"

    platform_roles ||--o{ platform_role_permissions : "FK CASCADE (role_id)"
    platform_permissions ||--o{ platform_role_permissions : "1:N (permission_id)"

    platform_operators ||--o{ platform_role_assignments : "subject (operator_id)"
    platform_roles ||--o{ platform_role_assignments : "role (role_id)"
    platform_authorization_delegations |o--o{ platform_role_assignments : "optional (delegation_id)"

    platform_operators ||--o{ platform_authorization_delegations : "delegator (delegator_operator_id)"
    platform_operators ||--o{ platform_authorization_delegations : "delegate (delegate_operator_id)"
    platform_roles ||--o{ platform_authorization_delegations : "allowed_role (allowed_role_id)"
```

### 3.2 Tables, Keys, Relationships & Indexes (`platform_iam`)

| Table | Primary Key | Physical FKs | Logical Relations | Key Unique / Lookup Indexes |
|---|---|---|---|---|
| `identity_users` | `id` (`uuid`) | — | 1:1 with `platform_operators` | `UNIQUE(normalized_user_name)`, `IX(normalized_email)` |
| `identity_user_claims` | `id` (`int` identity) | `user_id` → `identity_users.id` (CASCADE) | — | `IX(user_id)` |
| `identity_user_logins` | `(login_provider, provider_key)` | `user_id` → `identity_users.id` (CASCADE) | — | `IX(user_id)` |
| `identity_user_tokens` | `(user_id, login_provider, name)` | `user_id` → `identity_users.id` (CASCADE) | Stores TOTP key & recovery codes | PK |
| `auth_sessions` | `id` (`uuid`) | — | `platform_operator_id`, `identity_user_id`, `replaced_by_session_id` | `UNIQUE(refresh_token_hash)`, `IX(platform_operator_id)`, `IX(token_family_id)` |
| `mfa_challenges` | `id` (`uuid`) | — | `platform_operator_id`, `identity_user_id` | `UNIQUE(challenge_token_hash)`, `IX(platform_operator_id)` |
| `password_reset_tokens` | `id` (`uuid`) | — | `platform_operator_id`, `identity_user_id` | `UNIQUE(token_hash)`, `IX(platform_operator_id)` |
| `platform_operators` | `id` (`uuid`) | — | `identity_user_id` → `identity_users.id` | `UNIQUE(identity_user_id)`, `IX(status)` |
| `platform_permissions` | `id` (`uuid`) | — | Referenced by `platform_role_permissions.permission_id` | `UNIQUE(code)` (`platform.*`) |
| `platform_roles` | `id` (`uuid`) | — | Parent of `platform_role_permissions` | `UNIQUE(code)` |
| `platform_role_permissions` | `(role_id, permission_id)` | `role_id` → `platform_roles.id` (CASCADE) | `permission_id` → `platform_permissions.id` | Composite PK |
| `platform_role_assignments` | `id` (`uuid`) | — | `operator_id`, `role_id`, `assigned_by_operator_id`, `delegation_id`, `revoked_by_operator_id` | `IX(operator_id, status)`, `IX(role_id)` |
| `platform_authorization_delegations` | `id` (`uuid`) | — | `delegator_operator_id`, `delegate_operator_id`, `allowed_role_id`, `revoked_by_operator_id` | `IX(delegate_operator_id, status)`, `IX(delegator_operator_id)` |

---

## 4. Tenant Administration IAM Schema (`tenant_iam` in `cohesio_control_plane`)

### 4.1 Entity-Relationship Diagram

```mermaid
erDiagram
    identity_users ||--o{ identity_user_claims : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_logins : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_tokens : "FK CASCADE (user_id)"
    identity_users ||--|| accounts : "1:1 UNIQUE (identity_user_id)"

    accounts ||--o{ memberships : "1:N multi-Tenant (tenant_account_id)"
    accounts ||--o{ auth_sessions : "1:N (tenant_account_id, active_tenant_id)"
    auth_sessions ||--o| auth_sessions : "rotation (replaced_by_session_id)"
    accounts ||--o{ mfa_challenges : "1:N (tenant_account_id)"
    accounts ||--o{ password_reset_tokens : "1:N (tenant_account_id)"

    roles ||--o{ role_permissions : "FK CASCADE (role_id)"
    permissions ||--o{ role_permissions : "1:N (permission_id)"

    memberships ||--o{ role_assignments : "subject (membership_id)"
    roles ||--o{ role_assignments : "role (role_id)"
    authorization_delegations |o--o{ role_assignments : "optional (delegation_id)"

    memberships ||--o{ authorization_delegations : "grantor (granting_membership_id)"
    memberships ||--o{ authorization_delegations : "delegate (delegate_membership_id)"
    roles ||--o{ authorization_delegations : "allowed_role (allowed_role_id)"
```

### 4.2 Tables, Keys, Relationships & Indexes (`tenant_iam`)

| Table | Primary Key | Physical FKs | Logical Relations & Ownership | Key Unique / Lookup Indexes |
|---|---|---|---|---|
| `identity_users` | `id` (`uuid`) | — | 1:1 with `accounts` | `UNIQUE(normalized_user_name)`, `IX(normalized_email)` |
| `identity_user_claims` | `id` (`int` identity) | `user_id` → `identity_users.id` (CASCADE) | — | `IX(user_id)` |
| `identity_user_logins` | `(login_provider, provider_key)` | `user_id` → `identity_users.id` (CASCADE) | Google `sub` / GitHub user ID | `IX(user_id)` |
| `identity_user_tokens` | `(user_id, login_provider, name)` | `user_id` → `identity_users.id` (CASCADE) | TOTP key & recovery codes | PK |
| `auth_sessions` | `id` (`uuid`) | — | `tenant_account_id`, `identity_user_id`, `active_tenant_id`, `replaced_by_session_id` | `UNIQUE(refresh_token_hash)`, `IX(tenant_account_id)`, `IX(token_family_id)` |
| `mfa_challenges` | `id` (`uuid`) | — | `tenant_account_id`, `identity_user_id`, `requested_tenant_id` | `UNIQUE(challenge_token_hash)`, `IX(tenant_account_id)` |
| `password_reset_tokens` | `id` (`uuid`) | — | `tenant_account_id`, `identity_user_id` | `UNIQUE(token_hash)`, `IX(tenant_account_id)` |
| `accounts` | `id` (`uuid`) | — | `identity_user_id` → `identity_users.id` | `UNIQUE(identity_user_id)`, `IX(status)` |
| `memberships` | `id` (`uuid`) | — | `tenant_account_id` → `accounts.id`; `tenant_id` → Tenancy | `IX(tenant_account_id, tenant_id)`, `IX(tenant_id, status)` |
| `permissions` | `id` (`uuid`) | — | Referenced by `role_permissions.permission_id` | `UNIQUE(code)` (`tenant.*`) |
| `roles` | `id` (`uuid`) | — | `tenant_id` (`NULL` = `SystemDefined`, UUID = `TenantDefined`) | `UNIQUE(tenant_id, code)` |
| `role_permissions` | `(role_id, permission_id)` | `role_id` → `roles.id` (CASCADE) | `permission_id` → `permissions.id` | Composite PK |
| `role_assignments` | `id` (`uuid`) | — | `tenant_id`, `membership_id` → `memberships.id`, `role_id` → `roles.id`, `delegation_id`, `scope_type` (`Tenant`/`Academy`/`Resource`) + `scope_id` | `IX(tenant_id, membership_id, status)`, `IX(role_id)` |
| `authorization_delegations` | `id` (`uuid`) | — | `tenant_id`, `granting_membership_id`, `delegate_membership_id`, `allowed_role_id`, `scope_type` + `scope_id` | `IX(tenant_id, delegate_membership_id, status)` |

---

## 5. Academy IAM Schema (`academy_iam` in Per-Academy Database)

Every Academy runs in its own isolated database (`cohesio_academy_dev` in local dev, resolved per request by `IAcademyConnectionStringProvider`).

### 5.1 Entity-Relationship Diagram

```mermaid
erDiagram
    identity_users ||--o{ identity_user_claims : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_logins : "FK CASCADE (user_id)"
    identity_users ||--o{ identity_user_tokens : "FK CASCADE (user_id)"
    identity_users ||--|| accounts : "1:1 UNIQUE (identity_user_id)"

    accounts ||--|| memberships : "1:1 UNIQUE per Academy DB (academy_account_id)"
    accounts ||--o{ auth_sessions : "1:N (academy_account_id)"
    auth_sessions ||--o| auth_sessions : "rotation (replaced_by_session_id)"
    accounts ||--o{ mfa_challenges : "1:N (academy_account_id)"
    accounts ||--o{ password_reset_tokens : "1:N (academy_account_id)"

    roles ||--o{ role_permissions : "FK CASCADE (academy_role_id)"
    permissions ||--o{ role_permissions : "1:N (academy_permission_id)"

    memberships ||--o{ role_assignments : "subject per ADR-0025 (membership_id)"
    roles ||--o{ role_assignments : "role (role_id)"
    authorization_delegations |o--o{ role_assignments : "optional (delegation_id)"

    memberships ||--o{ authorization_delegations : "delegator (delegator_membership_id)"
    memberships ||--o{ authorization_delegations : "delegate (delegate_membership_id)"
    roles ||--o{ authorization_delegations : "allowed_role (allowed_role_id)"
```

### 5.2 Tables, Keys, Relationships & Indexes (`academy_iam`)

| Table | Primary Key | Physical FKs | Logical Relations & Branch Scope | Key Unique / Lookup Indexes |
|---|---|---|---|---|
| `identity_users` | `id` (`uuid`) | — | 1:1 with `accounts` | `UNIQUE(normalized_user_name)`, `IX(normalized_email)` |
| `identity_user_claims` | `id` (`int` identity) | `user_id` → `identity_users.id` (CASCADE) | — | `IX(user_id)` |
| `identity_user_logins` | `(login_provider, provider_key)` | `user_id` → `identity_users.id` (CASCADE) | Google `sub` / GitHub user ID | `IX(user_id)` |
| `identity_user_tokens` | `(user_id, login_provider, name)` | `user_id` → `identity_users.id` (CASCADE) | TOTP key & recovery codes | PK |
| `auth_sessions` | `id` (`uuid`) | — | `academy_id`, `academy_account_id`, `identity_user_id`, `replaced_by_session_id` | `UNIQUE(refresh_token_hash)`, `IX(academy_account_id)`, `IX(token_family_id)` |
| `mfa_challenges` | `id` (`uuid`) | — | `academy_id`, `academy_account_id`, `identity_user_id` | `UNIQUE(challenge_token_hash)`, `IX(academy_account_id)` |
| `password_reset_tokens` | `id` (`uuid`) | — | `academy_id`, `academy_account_id`, `identity_user_id` | `UNIQUE(token_hash)`, `IX(academy_account_id)` |
| `accounts` | `id` (`uuid`) | — | `academy_id`, `identity_user_id` (`Locked` distinct from `Suspended`) | `UNIQUE(identity_user_id)`, `UNIQUE(normalized_login_identifier)`, `IX(status)` |
| `memberships` | `id` (`uuid`) | — | 1:1 `academy_account_id` → `accounts.id` | `UNIQUE(academy_account_id)`, `IX(academy_id, status)` |
| `permissions` | `id` (`uuid`) | — | Rejects `platform.*` & `tenant.*` prefixes | `UNIQUE(code)` |
| `roles` | `id` (`uuid`) | — | `academy_id`, `is_system_role`, `is_protected` | `UNIQUE(code)` |
| `role_permissions` | `(academy_role_id, academy_permission_id)` | `academy_role_id` → `roles.id` (CASCADE) | `academy_permission_id` → `permissions.id` | Composite PK |
| `role_assignments` | `id` (`uuid`) | — | `academy_id`, `membership_id` → `memberships.id`, `role_id`, `delegation_id`, `scope_type` (`Academy`/`Branch`/`Resource`) + `scope_id` (`BranchId` validated by `IAcademyBranchValidator`) | `IX(academy_id, membership_id, status)`, `IX(role_id)` |
| `authorization_delegations` | `id` (`uuid`) | — | `academy_id`, `delegator_membership_id`, `delegate_membership_id`, `allowed_role_id`, `scope_type` + `scope_id` | `IX(academy_id, delegate_membership_id, status)` |

---

## 6. Reusable BuildingBlocks Idempotency Table (Opt-In per Module)

Any module `DbContext` calling `modelBuilder.ConfigureIdempotencyRecords(schema)` (from `Cohesio.BuildingBlocks.Infrastructure`) adds:

| Table | Primary Key | Key Columns | Indexes |
|---|---|---|---|
| `{schema}.idempotency_records` | `id` (`uuid`) | `key`, `scope`, `scope_id`, `operation_name`, `request_hash`, `hash_algorithm`, `status`, `response`, `created_at_utc`, `completed_at_utc`, `expires_at_utc`, `failure_code` | `UNIQUE(key, scope, scope_id, operation_name)`, `IX(expires_at_utc)` |

*(Not yet enabled in IAM `v1.3` migrations; ready for invitation, provisioning, and billing workflows.)*

---

## 7. Known Database Design Notes & Future Schema Additions

1. **Tenant System-Defined Roles Uniqueness (`NULL` semantics in PostgreSQL):** `ix_roles_tenant_id_code` is a standard unique index on `(tenant_id, code)`. In PostgreSQL < 15 / standard `NULLS DISTINCT`, two rows with `tenant_id IS NULL` and the same `code` would not collide unless `NULLS NOT DISTINCT` or a partial unique index `WHERE tenant_id IS NULL` is added. Application checks `ExistsByCodeAsync` before insert, and adding a partial unique index in a follow-up migration is recommended before production.
2. **Future Tables (Planned Post-v1.3):**
   - `platform_iam.customer_data_access_requests` & `emergency_access_grants`
   - `tenant_iam.invitations` & `academy_provisioning_requests`
   - `academy_iam.invitations` & `security_policies`
   - `{schema}.idempotency_records` & `{schema}.outbox_messages` (when cross-module integration events are introduced)

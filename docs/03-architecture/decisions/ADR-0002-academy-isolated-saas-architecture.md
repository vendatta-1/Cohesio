# ADR-0002: Academy-Isolated SaaS Architecture

| Property | Value |
|---|---|
| ADR ID | ADR-0002 |
| Status | Accepted |
| Date | 2026-12-11 |
| Decision Area | SaaS Architecture and Data Isolation |

## 1. Context

Cohesio is a multi-tenant SaaS platform that provides independently
branded educational platforms to customers.

Each Academy must experience Cohesio as an independent platform.
Its users must not need to understand or interact with other Academies
or the underlying Cohesio infrastructure.

A Tenant may own multiple Academies. Each Academy operates independently
while Cohesio centrally manages subscriptions, infrastructure,
provisioning, monitoring, and platform operations.

The architecture must provide strong customer data isolation without
requiring a separate application codebase for every Academy.

## 2. Decision

Cohesio adopts an Academy-isolated SaaS architecture consisting of:

1. A central Control Plane.
2. Independent Academy Data Plane environments.
3. Shared application code and runtime initially.
4. Centralized background processing and integration capabilities.

Each Academy is an independent logical application environment.

## 3. Control Plane

The Control Plane owns platform-wide management responsibilities:

- Tenant and Academy registration.
- Organizational metadata.
- Subscription and billing management.
- Domain registration and routing metadata.
- Academy database registration and provisioning metadata.
- Platform administrator identities and authorization.
- Academy user directory projections.
- Platform-wide statistics and reporting.
- Infrastructure monitoring and health checks.
- Operational audit records.
- Background job orchestration and monitoring.

The Control Plane does not own Academy operational records.

## 4. Academy Data Plane

Every Academy has its own operational database.

Each Academy independently owns:

- Local user accounts.
- Authentication credentials.
- Roles and permissions.
- Academy-specific profiles.
- Courses and curriculum.
- Enrollments and academic participation.
- Attendance and assessments.
- Grades and learning progress.
- Academy operational settings.

Academy identity and access management must not depend on another
Academy's user records.

The same human may have separate accounts in different Academies.
No automatic global identity relationship is established between
those accounts.

## 5. Application Runtime

The initial implementation uses a shared application codebase and
shared application runtime.

The application resolves the Academy context from its verified
domain and routes operations to the corresponding Academy database.

The architecture must not assume that shared application runtime
means shared customer identity, authorization, or operational data.

Dedicated application deployments or infrastructure may be introduced
for individual customers in the future without changing the
fundamental ownership boundaries.

## 6. Central Academy User Directory

The Control Plane maintains a denormalized projection of Academy users.

Its purposes include:

- Platform-wide statistics.
- Academy user counts.
- Account-status summaries.
- Operational management.
- Platform reporting.

The Academy database remains the source of truth for its users.

The central projection:

- Is identified by Academy ID and Academy-local User ID.
- Does not establish a global identity shared between Academies.
- Does not authenticate Academy users.
- Must not contain password hashes, MFA secrets, refresh tokens,
  recovery codes, or other authentication secrets.
- Must be updated through reliable background synchronization.
- Must tolerate eventual consistency and support reconciliation.

Personal information copied into the projection must be limited to
approved platform management and reporting purposes.

## 7. Background Processing and Integration

Cohesio provides reliable background-processing capabilities for
platform-wide and Academy-specific operations.

Responsibilities include:

- Academy database provisioning.
- Database migration orchestration.
- User-directory synchronization.
- Subscription lifecycle processing.
- Domain reservation and release.
- Notifications.
- Health monitoring.
- Backup coordination.
- Operational reconciliation.
- Failed-operation recovery.

Background processing may initially run within shared application
infrastructure. It can be deployed independently when justified.

Cross-database operations must use explicit contracts and reliable
integration patterns rather than assuming distributed ACID transactions.

## 8. Platform Administration

Cohesio platform administration is separate from Academy administration.

Platform operators manage SaaS infrastructure, subscriptions,
provisioning, monitoring, and operational health.

Their access to Academy customer data must be separately authorized,
limited, and audited.

Infrastructure monitoring permissions do not automatically grant
permission to inspect private academic records.

Platform identities and Academy identities belong to separate
authorization contexts.

## 9. Consequences

### Positive

- Independent customer experiences.
- Stronger logical data isolation.
- Independent Academy identity systems.
- Centralized SaaS operations.
- Easier platform-wide reporting.
- A path toward dedicated customer infrastructure.
- Reduced need for duplicated application deployments.

### Trade-offs

- More complex database provisioning and migration orchestration.
- Cross-Academy reporting requires aggregation.
- Central projections require reliable synchronization.
- Academy-specific identity management must be isolated.
- Shared runtime requires strict context resolution and isolation tests.
- Operational monitoring must work across many databases.

## 10. Security Requirements

- Academy context must be resolved and validated server-side.
- Client input must never select arbitrary database connections.
- Academy database credentials must be protected.
- Academy operations must remain isolated.
- Central projections must not be treated as authentication sources.
- Cross-Academy access must not be implicit.
- Platform administrative access must be separately authorized and audited.

## 11. Future Considerations

The architecture may later support:

- Customer-owned custom domains.
- Dedicated application deployments.
- Dedicated database servers.
- Independent Academy scaling.
- Advanced analytics and data warehousing.
- Explicit integrations between Academies.

These capabilities do not change the initial isolation principles.

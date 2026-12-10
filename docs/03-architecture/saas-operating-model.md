# Cohesio SaaS Operating Model

| Property | Value |
|---|---|
| Document ID | COH-ARCH-SAAS-001 |
| Status | Draft |
| Version | 0.1 |
| Date | 2026-12-11 |
| Related ADR | ADR-0002 |

## 1. Overview

Cohesio is a SaaS platform that provides independently operated,
branded educational platforms to customers.

Each Academy experiences Cohesio as its own platform.

Academies share the Cohesio application implementation and may share
runtime infrastructure, but their identities, credentials, permissions,
and operational data are independently managed.

The architecture has three operational areas:

- Control Plane
- Academy Data Plane
- Background Processing and Integration

## 2. Control Plane

The Control Plane is responsible for operating the Cohesio SaaS itself.

It owns:

- Tenant and Academy registration.
- Organizational metadata.
- Subscription and billing management.
- Domain registration and routing metadata.
- Academy database registration and provisioning metadata.
- Platform administrator identities and permissions.
- Academy user directory projections.
- Platform-wide statistics.
- Infrastructure monitoring and health checks.
- Operational audit records.
- Background processing orchestration.

The Control Plane must not become the owner of Academy operational
records.

## 3. Academy Data Plane

Each Academy operates as an independent logical application environment.

Every Academy owns its own database.

Its database contains:

- Local user accounts.
- Authentication credentials.
- Roles and permissions.
- User profiles.
- Courses and curriculum.
- Enrollments.
- Attendance.
- Assignments and submissions.
- Assessments and grades.
- Learning progress.
- Academy operational configuration.

The same person may independently register in multiple Academies.

No global student identity or automatic account linking is assumed.

## 4. Shared Application Runtime

Initially, Cohesio uses one shared application codebase and runtime.

The application resolves the Academy context using the verified
incoming domain and trusted server-side organizational metadata.

The resolved Academy determines the operational database.

The client must never select an arbitrary Academy database or connection.

Shared runtime does not imply shared customer identity, authorization,
or operational data.

Dedicated application deployments and infrastructure may be introduced
for individual customers later.

## 5. Academy User Directory

The Control Plane maintains a denormalized directory projection
of Academy users.

The projection supports:

- Platform-wide user statistics.
- Per-Academy user counts.
- Account-status summaries.
- Operational management.
- Approved platform reporting.

The Academy database remains the source of truth.

The logical identity of a projected user is:

(AcademyId, AcademyUserId)

The projection must not be used to authenticate Academy users.

It must not contain password hashes, refresh tokens, MFA secrets,
recovery codes, or other authentication secrets.

Synchronization uses reliable background processing and must tolerate
eventual consistency.

Only personal information required for approved platform purposes
should be copied.

## 6. Background Processing

Background processing supports operations that cannot or should not
be performed as part of an interactive HTTP request.

Responsibilities include:

- Academy database provisioning.
- Database migration orchestration.
- User-directory synchronization.
- Subscription lifecycle processing.
- Domain reservation and release.
- Notifications.
- Health monitoring.
- Backup coordination.
- Reconciliation.
- Failed-operation recovery.

Background processing may initially share application infrastructure.
It can be independently deployed when operational needs justify it.

## 7. Platform Administration

Platform administration is separate from Academy administration.

Platform operators manage:

- Tenants and Academies.
- Subscriptions.
- Provisioning.
- Database health.
- Infrastructure health.
- Background jobs.
- Platform configuration.
- Operational incidents.
- Platform audit records.

Platform permissions do not automatically grant access to private
Academy academic records.

Customer-data access requires separate authorization, a defined purpose,
and auditing.

## 8. Data Ownership Boundaries

| Data | Authoritative owner |
|---|---|
| Tenant and Academy metadata | Control Plane |
| Subscription information | Control Plane |
| Domain registration | Control Plane |
| Academy database registration | Control Plane |
| Platform administrator identity | Control Plane |
| Academy user account | Academy database |
| Academy credentials | Academy database |
| Academy roles and permissions | Academy database |
| Academy user profile | Academy database |
| Academic and operational records | Academy database |
| Academy user statistics projection | Control Plane, derived |
| Infrastructure health information | Control Plane |

Derived data in the Control Plane does not transfer ownership of
the underlying Academy records.

## 9. Cross-Database Integration

The architecture must not assume that a transaction can atomically
update the Control Plane and an Academy database.

Cross-database operations use explicit contracts and reliable
integration patterns.

Where appropriate, use:

- Transactional Outbox.
- Idempotent consumers.
- Retry policies.
- Dead-letter handling.
- Reconciliation jobs.
- Operational observability.

## 10. Isolation Requirements

- Every request must resolve its Academy context server-side.
- Database routing must use trusted server-side metadata.
- Academy database credentials must be protected.
- Academy data must not be exposed to another Academy.
- Cross-Academy access must be explicit.
- Platform administration must use a separate authorization context.
- Automated tests must verify Academy isolation.

## 11. Future Evolution

The architecture should allow:

- Custom customer-owned domains.
- Dedicated Academy application deployments.
- Dedicated database servers.
- Independent Academy scaling.
- Data warehouse and advanced analytics.
- Explicit integrations between Academies.

These capabilities do not change the initial ownership boundaries.

## 12. Related Documentation

- ADR-0001: Module-Owned Presentation
- ADR-0002: Academy-Isolated SaaS Architecture
- Architecture Overview
- Tenancy SRS
- Identity and Access Management SRS

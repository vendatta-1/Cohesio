# ADR-0013: Independent Academy Databases

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Decision Makers | Cohesio Architecture |
| Related | ADR-0002, ADR-0011, Tenancy Domain Model |

## Context

Each Academy represents an independently managed educational platform.

Academy operational records include local accounts, credentials,
People, academic catalog, enrollments, assessments, grades, and
learning progress.

The Control Plane requires central organizational metadata and
selected projections for platform administration and reporting.

## Decision

Use a central Control Plane database and one independent operational
database per Academy.

### Control Plane Database

Owns authoritative records for:

- Tenant.
- Academy.
- Branch.
- Academy domains.
- Academy database registrations.
- Platform IAM.
- Tenant Administration IAM.
- Subscription and Billing records.
- Academy provisioning metadata.
- Approved Academy directory projections.

### Academy Operational Database

Each Academy database owns its local operational records, including:

- Academy IAM accounts and credentials.
- Academy roles and permissions.
- People and profiles.
- Academic catalog and curriculum.
- Course offerings and enrollment.
- Teaching and scheduling.
- Attendance and assessments.
- Grades and learning progress.
- Academy-specific operational configuration.

Each Academy database maintains its own module persistence boundaries.

## Provisioning

An Academy database must be provisioned and initialized before
the Academy becomes operational.

The Control Plane stores an AcademyDatabaseRegistration identifying
the assigned operational database.

Provisioning is an orchestrated workflow rather than a distributed
ACID transaction.

The workflow must support retries, failure handling, idempotency,
observability, and reconciliation.

## Isolation

Academy operational databases must not be shared between Academies.

Cross-Academy queries must not rely on direct SQL joins or shared
operational schemas.

Cross-Academy reporting and integrations require explicit,
authorized data exchange or derived projections.

Each Academy database must support independent migrations,
backup, and restoration.

Database connection secrets must be protected and must never be
exposed through ordinary organizational APIs.

## Application Runtime

The initial deployment uses a shared application codebase and runtime.

Independent databases provide logical operational isolation;
they do not require a separate application process or deployment
for every Academy.

Dedicated deployments and database infrastructure may be introduced
later when justified.

## Consequences

### Positive

- Academy operational data has clear ownership.
- Database isolation supports independent backup and restoration.
- Academy IAM and academic operations remain local.
- The Control Plane remains focused on platform coordination.
- The platform can evolve toward dedicated infrastructure.

### Trade-offs

- Database provisioning and migration require orchestration.
- Cross-Academy analytics requires explicit data pipelines.
- Operational monitoring and database lifecycle management become
  more complex.
- Distributed operations require reliable messaging and reconciliation.

## Alternatives Rejected

### One Shared Operational Database for All Academies

Rejected because it weakens the required Academy isolation boundary.

### One Application Deployment per Academy Initially

Rejected because it introduces operational complexity without
being necessary for the initial logical isolation model.

### Control Plane as a Copy of Academy Operational Data

Rejected because Academy modules must retain ownership of their
operational records.

## Status

Accepted.

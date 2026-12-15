# Platform IAM — Entity and Database Reference

**Document ID:** COH-REF-PLATFORM-IAM-ENTITY
**Version:** 0.1
**Status:** Initial Reference
**Bounded Context:** Platform IAM
**System:** Cohesio

---

## 1. Purpose

This document provides the entity-oriented reference for the Platform IAM bounded context.

It identifies the principal domain entities, aggregate boundaries, persistence responsibilities, and relationships between domain concepts and their database representations.

It is a navigation and consistency reference. It does not replace:

- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/08-data/platform-iam-data-model.md`

The data model remains the authoritative detailed persistence specification.

---

## 2. Database Ownership

Platform IAM owns its identity and authorization data within the Cohesio Control Plane database.

Platform IAM does not own:

- Tenant business records.
- Academy academic records.
- Academy user accounts.
- Academy-local roles and permissions.
- Academy-local authentication credentials.
- Customer academic data.

The Platform IAM database must not become a shared storage area for other bounded contexts.

Other modules interact with Platform IAM through explicit application contracts and integration contracts.

### 2.1 Identity context

Platform IAM manages Cohesio platform operators.

Its identities are distinct from:

- Tenant Administration IAM identities.
- Academy IAM identities.

An identity belonging to another context must not automatically be treated as a Platform Operator.

---

## 3. Entity and Aggregate Reference

The following table identifies the principal concepts and their persistence responsibilities.

| Entity / Concept | Aggregate Root | Persistence Responsibility |
|---|---|---|
| Platform Operator | Yes | Platform operator identity and lifecycle |
| Platform Role | Yes | Platform role definition |
| Permission | Yes or controlled catalog entity | Permission catalog |
| Role Permission | No | Role-to-permission association |
| Role Assignment | Yes | Assignment of a role to an actor and scope |
| Authorization Delegation | Yes | Delegated administrative authority |
| Customer Data Access Request | Yes | Request for controlled customer-data access |
| Customer Data Access Grant | Yes | Approved and bounded customer-data access |
| Emergency Access Request | Yes | Emergency access request and justification |
| Emergency Access Authorization | Yes | Approved emergency authorization |
| Approval Record | Depends on ownership | Approval evidence |
| Security Event | No, unless separately modeled as an aggregate | Security event and audit record |
| Access Usage Record | No, unless separately modeled as an aggregate | Evidence of granted access usage |

The final aggregate boundaries are governed by the domain model and lifecycle specifications.

A database table does not automatically imply an aggregate root.

---

## 4. Core Entity Responsibilities

### 4.1 Platform Operator

Represents a human or otherwise authorized operator identity within the Cohesio platform administration context.

Responsibilities include:

- Operator identity and status.
- Authentication association with the platform identity system.
- Operator lifecycle.
- Eligibility for role assignments.
- Security-related account state.

The operator identity is not a Tenant or Academy user identity.

Authentication credentials are managed through the selected identity infrastructure, not duplicated into unrelated domain tables.

### 4.2 Platform Role

Represents a named collection of permissions that can be assigned within the Platform IAM context.

Responsibilities include:

- Role identity and name.
- Description and classification.
- Active or inactive state.
- Assignment eligibility.
- Role-permission association.

A role does not independently authorize an operation without a valid assignment and applicable scope.

### 4.3 Permission

Represents an explicit platform capability.

Permission identifiers must be stable and machine-readable.

Examples of permission categories include:

- Operator management.
- Role and permission administration.
- Delegation management.
- Tenant administration.
- Customer-data access governance.
- Emergency access governance.
- Security and audit operations.

A permission is not equivalent to a role.

### 4.4 Role Permission

Associates a Platform Role with a Permission.

This association must preserve the integrity of the permission catalog.

The same permission must not be duplicated within one role.

### 4.5 Role Assignment

Represents the assignment of a Platform Role to an eligible actor within a defined scope.

The assignment must preserve:

- Assigned actor.
- Role.
- Scope.
- Assigning actor.
- Assignment lifecycle.
- Effective period where applicable.
- Approval evidence where required.

Role assignments are independently managed records. An operator may have multiple assignments.

There is no global `Operator.Role` field that replaces assignment records.

### 4.6 Authorization Delegation

Represents authority delegated by an authorized actor to another actor.

Delegation must constrain:

- Delegating actor.
- Receiving actor.
- Permitted roles or permissions.
- Permitted scope.
- Validity period.
- Delegation lifecycle.
- Revocation and expiration.

Delegation does not transfer unlimited authority.

### 4.7 Customer Data Access Request

Represents a request to access customer-owned data for a defined and legitimate purpose.

A request must contain sufficient information to evaluate:

- Requesting operator.
- Tenant.
- Academy.
- Purpose and justification.
- Requested operations.
- Requested access boundaries.
- Requested validity period.
- Approval requirements.
- Decision and decision evidence.

A request is not an authorization grant.

### 4.8 Customer Data Access Grant

Represents the actual approved authorization to access customer academic data.

A grant is created only after the required approval conditions are satisfied.

It must identify:

- The approved request.
- The authorized operator or actors.
- The target Tenant.
- The target Academy.
- The permitted operations.
- The permitted data boundaries.
- The effective period.
- The grant lifecycle.
- The revocation state.

A grant must not exceed the authority approved in its originating request.

### 4.9 Emergency Access Request

Represents a request for exceptional access due to an urgent operational or security situation.

It must preserve:

- Requesting actor.
- Target customer context.
- Emergency reason.
- Requested access.
- Justification.
- Approval or emergency authorization procedure.
- Required review evidence.

An emergency request does not itself grant access.

### 4.10 Emergency Access Authorization

Represents the resulting exceptional authorization.

It must be explicitly bounded by:

- Authorized operator.
- Tenant and Academy context where customer academic data is involved.
- Permitted operations.
- Access boundaries.
- Start and expiration times.
- Emergency justification.
- Approval or activation evidence.
- Mandatory audit and post-access review.

Emergency authorization must not become a permanent substitute for normal role assignment or customer-data access governance.

### 4.11 Approval Record

Represents evidence of a decision made during a controlled authorization workflow.

Approval records must identify the relevant request, decision maker, decision, timestamp, and any required justification.

Approval evidence must remain traceable even if the associated request later changes lifecycle state.

### 4.12 Security Event and Access Usage Record

Security events and access usage records provide evidence of security-relevant activity.

They support:

- Investigation.
- Accountability.
- Monitoring.
- Compliance evidence.
- Post-access review.
- Operational reconciliation.

These records must not be treated as mutable substitutes for the underlying authorization entities.

---

## 5. Aggregate Boundaries

The following boundaries are the intended domain ownership model.

| Aggregate | Owns / Controls |
|---|---|
| Platform Operator | Operator-specific state and lifecycle |
| Platform Role | Role definition and its permission associations |
| Permission Catalog | Permission definitions and catalog governance |
| Role Assignment | One actor's role assignment within one scope |
| Authorization Delegation | One delegation and its constraints |
| Customer Data Access Request | Request, justification, and decision workflow |
| Customer Data Access Grant | Approved access authorization and its lifecycle |
| Emergency Access Request | Emergency request and its decision workflow |
| Emergency Access Authorization | Active emergency authorization and its lifecycle |

Cross-aggregate references should use identifiers rather than direct mutable object ownership.

Aggregate boundaries must be respected by application workflows and repositories.

---

## 6. Persistence Reference

The detailed database model is maintained in:

`docs/08-data/platform-iam-data-model.md`

The following is a conceptual mapping guide, not a replacement schema.

| Persistence Area | Main Responsibilities |
|---|---|
| Identity tables | Platform authentication identity |
| Operator tables | Operator-specific domain information |
| Role tables | Platform role definitions |
| Permission tables | Permission catalog |
| Role-permission tables | Role-to-permission associations |
| Scope representation | Platform and customer-context scope references |
| Role assignment tables | Actor-role-scope assignments |
| Delegation tables | Delegated authority and constraints |
| Customer access request tables | Customer-data access requests |
| Customer access grant tables | Actual customer-data authorization |
| Approval tables | Approval and decision evidence |
| Emergency request tables | Emergency access requests |
| Emergency authorization tables | Active or historical emergency authorizations |
| Access usage tables | Usage and review evidence |
| Security event and audit tables | Security activity and accountability |
| Session tables | Session and security-state management |
| Outbox tables | Pending integration messages |
| Inbox tables | Consumed-message deduplication and processing state |
| Idempotency tables | Idempotent operation tracking where required |

Actual table names, columns, constraints, indexes, and relationships must follow the detailed data model.

Do not create duplicate tables merely to match the conceptual names in this reference.

---

## 7. Required Persistence Invariants

The following invariants must be preserved by the persistence model.

1. A role assignment must reference an existing eligible actor and role.
2. A role-permission association must reference valid role and permission records.
3. Duplicate role-permission associations must be prevented.
4. A role assignment must have a valid scope.
5. A delegation must not grant authority beyond the delegator's own assignable authority.
6. A customer-data access request must identify its target Tenant and Academy.
7. A customer-data access grant must identify both its Tenant and Academy.
8. A grant must reference its originating approved request.
9. A grant must not contain operations or boundaries exceeding its approval.
10. An emergency access request must remain distinct from its resulting authorization.
11. An emergency authorization must have a defined expiration.
12. Revoked or expired grants must not authorize new access.
13. Approval and access-use evidence must remain auditable.
14. Outbox messages must be committed atomically with the local state changes they represent.
15. Inbox processing must be idempotent.
16. Security-sensitive state changes must not rely solely on client-provided identifiers or claims.

The detailed data model defines the actual database constraints required to enforce these invariants.

---

## 8. Cross-Context References

Platform IAM may store references to entities owned by other contexts.

Examples include:

- Tenant identifiers.
- Academy identifiers.
- Subscription or service-state references.
- External service and integration identifiers.

These references do not transfer ownership.

Platform IAM must not directly update another module's tables.

For customer academic-data access, the target must be identified by the combination of Tenant and Academy.

Tenant-level administration and metadata operations are governed separately through Tenant-scoped authorization.

---

## 9. Audit and Retention

Platform IAM must preserve accountability for security-sensitive operations, including:

- Operator creation, activation, suspension, and deactivation.
- Role and permission changes.
- Role assignments and revocations.
- Delegation creation and revocation.
- Customer-data access requests and decisions.
- Customer-data access grant activation and revocation.
- Emergency access requests and authorizations.
- Actual privileged access usage.
- Authentication and session security events.

Entity audit metadata is not a substitute for immutable security audit evidence.

Retention, archival, and eventual erasure rules must follow the security and data-retention policies.

---

## 10. Database Objects Not Automatically Required

The following objects are not assumed to exist merely because they may be useful:

- Database views.
- Stored procedures.
- Database triggers.
- Scheduled database jobs.
- Materialized views.

They should be introduced only when a documented requirement justifies them.

Application-owned workflows and explicit persistence services are preferred for domain behavior.

Database constraints remain necessary for data integrity.

---

## 11. Related Documents

### Domain
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`

### Requirements
- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`

### Architecture
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`

### Security
- `docs/06-security/platform-iam-security-model.md`
- `docs/06-security/platform-iam-authorization-catalog.md`

### API and Data
- `docs/07-api/platform-iam-api-contract.md`
- `docs/08-data/platform-iam-data-model.md`

### Engineering and Testing
- `docs/09-engineering/platform-iam-implementation-plan.md`
- `docs/10-testing/platform-iam-testing-strategy.md`

---

## 12. Maintenance Rules

This document must be updated when:

- An aggregate boundary changes.
- A persisted domain entity is introduced or removed.
- Ownership of persisted data changes.
- A persistence invariant changes.
- A new cross-context reference becomes part of the model.

Detailed schema changes belong in the data model document.

Domain behavior changes belong in the domain model or lifecycle document.

---

## 13. Version History

| Version | Status | Description |
|---|---|---|
| 0.1 | Initial Reference | Establishes the Platform IAM entity and database reference. |

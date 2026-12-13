# Platform IAM — Business Rules

**Document ID:** COH-RULE-PLATFORM-IAM
**Version:** 0.1
**Status:** Initial Reference
**Bounded Context:** Platform IAM
**System:** Cohesio

---

## 1. Purpose

This document consolidates the business rules governing Platform IAM.

It provides a practical reference for implementing and reviewing:

- Operator identity.
- Roles and permissions.
- Scoped assignments.
- Delegation.
- Customer-data access.
- Emergency access.
- Approval workflows.
- Security auditability.

It complements:

- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/06-security/platform-iam-authorization-catalog.md`

The SRS remains authoritative for requirements. The domain model and lifecycle documents remain authoritative for domain structure and state transitions.

---

## 2. General Authorization Rules

### PIR-001 — Identity Context Separation

Platform IAM manages platform operators only.

Platform Operator identities must remain distinct from Tenant Administration IAM and Academy IAM identities.

An identity in one context does not automatically establish identity or authority in another context.

### PIR-002 — Explicit Authorization

Every protected operation must be authorized through an explicit policy.

Being authenticated is not sufficient to perform an operation.

### PIR-003 — Deny by Default

If authorization cannot be established confidently, access must be denied.

Missing, malformed, expired, inconsistent, or ambiguous authorization data must never result in permissive access.

### PIR-004 — Server-Side Authority

Current server-side identity, assignment, delegation, and authorization state is authoritative.

Client-provided role names, scope identifiers, permission lists, or claims must not independently establish authorization.

### PIR-005 — No Global Operator Role

An operator may have multiple role assignments.

Authorization must not depend on a single global `Operator.Role` property.

### PIR-006 — Permission-Based Evaluation

Roles are collections of explicit permissions.

Protected operations must evaluate the required permission and applicable scope rather than relying only on role names.

### PIR-007 — Contextual Scope

Authorization must consider the relevant Platform, Tenant, Academy, Branch, or Resource scope where supported.

The scope must be validated against the target resource and ownership context.

### PIR-008 — No Implicit Cross-Customer Access

An authorization in one Tenant or Academy must not grant access to another Tenant or Academy unless an explicit and separately governed policy permits it.

### PIR-009 — No Client-Controlled Scope

A client-supplied TenantId or AcademyId is a requested target, not proof of authority.

The server must validate the target and the actor's effective permissions.

### PIR-010 — Permission Catalog Integrity

Permissions must have stable identifiers and explicit meanings.

Unknown or retired permission identifiers must not be treated as valid capabilities.

---

## 3. Operator Identity Rules

### PIR-011 — Operator Eligibility

Only an eligible and active Platform Operator may perform operations requiring operator authorization.

### PIR-012 — Suspended Operators

A suspended operator must not perform protected platform operations.

Suspension must invalidate or otherwise prevent use of relevant active sessions and credentials according to the security model.

### PIR-013 — Deactivated Operators

A deactivated operator must not authenticate or perform protected operations.

Historical assignments and audit evidence must remain available according to retention policy.

### PIR-014 — Operator Identity Ownership

Platform IAM is responsible for platform operator identity lifecycle and associated authorization state.

It must not create or modify customer IAM identities directly.

### PIR-015 — Authentication Is Not Authorization

Successful authentication establishes an authenticated identity.

It does not automatically establish any Tenant, Academy, customer-data, or emergency-access permission.

---

## 4. Role and Permission Rules

### PIR-016 — Role Composition

A role consists of an explicit collection of permissions.

A role must not grant capabilities that are absent from its permission collection.

### PIR-017 — Role Assignment Requirements

A role assignment must identify:

- The assigned actor.
- The role.
- The scope.
- The assigning actor.
- The assignment state.
- Effective dates where applicable.

### PIR-018 — Multiple Assignments

An operator may hold multiple valid role assignments.

Effective authorization is derived from all applicable assignments subject to scope and policy constraints.

### PIR-019 — Assignment Scope

A role assignment applies only to its explicitly defined scope and any inheritance rules formally defined in the authorization catalog.

Parent scope must not automatically imply every child permission.

### PIR-020 — Assignment Revocation

A revoked assignment must no longer contribute permissions to future authorization decisions.

Revocation must be auditable.

### PIR-021 — Role Deactivation

A deactivated role must not authorize new operations through its assignments.

Historical assignments must remain traceable.

### PIR-022 — Privileged Assignment

Privileged role assignments require the appropriate authority and approval controls defined by the authorization catalog.

### PIR-023 — Assignment Authority

An actor may assign only roles and scopes that the actor is explicitly authorized to delegate or administer.

Possessing a role does not automatically permit assigning that role to another actor.

### PIR-024 — Separation of Duties

Where the authorization catalog requires separation of duties, the same actor must not perform incompatible actions in the same governed workflow.

Approval requirements must be enforced server-side.

---

## 5. Delegation Rules

### PIR-025 — Explicit Delegation

Delegated authority must be represented by an explicit delegation record.

It must not be inferred from organizational relationships or role names.

### PIR-026 — Delegator Authority

A delegator must possess sufficient authority to delegate the requested capability and scope.

### PIR-027 — Delegation Boundaries

A delegation must define its allowed capabilities, scope, recipient, and validity period.

### PIR-028 — No Authority Escalation

A recipient must not obtain more authority through delegation than the delegator is permitted to delegate.

### PIR-029 — No Unrestricted Delegation Chains

Delegation chains must not create circular, unlimited, or uncontrolled authority escalation.

Further delegation is prohibited unless explicitly allowed by the governing policy.

### PIR-030 — Delegation Expiration

Expired delegations must not contribute to effective authorization.

### PIR-031 — Delegation Revocation

A revoked delegation must immediately cease to authorize future operations under the applicable consistency and revocation policy.

### PIR-032 — Delegation Auditability

Creation, modification, approval, expiration, and revocation of delegations must be auditable.

---

## 6. Customer Data Access Rules

Customer-data access is an exceptional, explicitly governed access path.

It is not a replacement for ordinary platform permissions, Tenant Administration IAM, or Academy IAM.

### PIR-033 — Separate Request and Grant

A Customer Data Access Request and Customer Data Access Grant are separate domain concepts and separate aggregate roots.

A request never authorizes access by itself.

### PIR-034 — Mandatory Customer Context

A customer academic-data access request must identify both:

- TenantId.
- AcademyId.

Both values are mandatory.

### PIR-035 — Tenant-Academy Consistency

The specified Academy must belong to the specified Tenant.

An inconsistent or unverified Tenant-Academy pair must be rejected.

### PIR-036 — Explicit Purpose

Every customer-data access request must include a legitimate and sufficiently specific business purpose.

Generic or unjustified access requests must not be approved.

### PIR-037 — Least Privilege

Requested access must be limited to the minimum operations and data boundaries necessary for the approved purpose.

### PIR-038 — Approval Before Grant

A Customer Data Access Grant may be created only after all required approval conditions are satisfied.

### PIR-039 — Grant Cannot Exceed Approval

The grant's operator, target context, operations, data boundaries, and validity period must not exceed the approved request.

### PIR-040 — No Cross-Academy Expansion

A grant for one Academy does not authorize access to another Academy, even if both Academies belong to the same Tenant.

A separate authorization is required.

### PIR-041 — Grant Expiration

An expired grant must not authorize new operations.

### PIR-042 — Grant Revocation

A revoked grant must not authorize new operations.

Relevant active sessions, access tokens, or cached authorization decisions must be invalidated or constrained according to the security consistency policy.

### PIR-043 — Access Usage Evidence

Actual privileged customer-data operations must produce the required access-usage and security audit evidence.

A grant alone is not evidence that access was actually exercised.

### PIR-044 — Tenant Metadata Administration Is Separate

Tenant-level metadata administration is governed through Tenant-scoped permissions.

It does not automatically require or imply a Customer Data Access Grant.

Conversely, Tenant metadata permissions do not authorize access to Academy academic records.

### PIR-045 — No Direct Ownership Transfer

A customer-data access grant does not transfer ownership of customer data to Platform IAM.

The relevant customer module remains the source of truth.

### PIR-046 — Controlled Access Path

Customer academic-data access must occur through an approved and auditable application boundary.

Direct database access must not be introduced as an implicit consequence of granting application-level access.

---

## 7. Emergency Access Rules

### PIR-047 — Separate Emergency Workflow

Emergency access must use a distinct emergency-access workflow.

It must not be represented as an ordinary role assignment.

### PIR-048 — Separate Request and Authorization

An Emergency Access Request does not authorize access.

A separate Emergency Access Authorization is required.

### PIR-049 — Explicit Emergency Justification

An emergency request must record the reason for exceptional access and the operational or security situation requiring it.

### PIR-050 — Bounded Authorization

Emergency authorization must define the authorized actor, target context, operations, boundaries, and expiration.

### PIR-051 — Minimum Necessary Access

Emergency access must be restricted to the minimum authority required to address the emergency.

### PIR-052 — Expiration Required

Every emergency authorization must have an explicit expiration.

Indefinite emergency authorizations are prohibited.

### PIR-053 — Immediate Revocation

Emergency authorization must be revocable.

Revoked or expired emergency authorization must not permit new operations.

### PIR-054 — Mandatory Audit

Emergency request, activation, usage, revocation, and review must be auditable.

### PIR-055 — Post-Access Review

Emergency access must be subject to the required post-access review.

Review must evaluate whether the access was justified and remained within the approved boundaries.

### PIR-056 — No Permanent Privilege

Emergency access must not silently create permanent role assignments, delegations, or ordinary customer-data grants.

---

## 8. Approval Rules

### PIR-057 — Explicit Approval Evidence

A workflow requiring approval must preserve evidence of the approval decision.

### PIR-058 — Authorized Approver

Only an actor authorized by the relevant approval policy may approve a request.

### PIR-059 — Approval Separation

Where separation of duties is required, the requester must not approve their own request.

### PIR-060 — Approval Scope

Approval applies only to the specific request and its approved scope.

A material change to the requested actor, target, operations, boundaries, or validity period must trigger the required re-evaluation and approval process.

### PIR-061 — Rejection

A rejected request must not produce an active authorization.

### PIR-062 — Cancellation

A cancelled request must not produce an authorization unless a separately governed workflow explicitly permits it.

### PIR-063 — Decision Traceability

Approval decisions must preserve decision maker, decision time, decision outcome, and required justification.

---

## 9. Lifecycle Rules

### PIR-064 — Valid State Transitions

Every authorization-related entity must follow its defined lifecycle.

Invalid state transitions must be rejected.

### PIR-065 — No Reactivation by Accident

Revoked or expired assignments, delegations, grants, and emergency authorizations must not become active through unrelated updates.

Any reactivation must follow an explicit policy and workflow.

### PIR-066 — Historical Evidence

Deactivation, expiration, and revocation must not erase required historical security evidence.

### PIR-067 — Time Evaluation

Validity periods must be evaluated using a consistent UTC time source.

Expiration checks must not depend on client-local time.

### PIR-068 — Concurrency Protection

Concurrent operations that could produce conflicting authorization state must use appropriate concurrency controls.

Examples include:

- Simultaneous approval and rejection.
- Concurrent revocation and use.
- Conflicting role assignment changes.
- Concurrent delegation changes.

### PIR-069 — Authorization Cache Safety

Any authorization caching mechanism must respect the required invalidation and freshness policy for privileged operations.

Stale cached authorization must not bypass revocation or expiration.

---

## 10. Integration and Reliability Rules

### PIR-070 — Explicit Integration Contracts

Cross-context communication must use explicit application or integration contracts.

### PIR-071 — No Cross-Module Repository Access

Platform IAM must not directly query or mutate another module's private persistence through its repositories or DbContext.

### PIR-072 — No Distributed ACID Assumption

Cross-module workflows must not assume a distributed database transaction.

### PIR-073 — Outbox Atomicity

An integration message describing a committed Platform IAM state change must be persisted through the Outbox in the same local transaction as that state change.

### PIR-074 — Idempotent Consumption

Incoming integration messages must be processed idempotently.

Duplicate delivery must not produce duplicate business effects.

### PIR-075 — Eventual Consistency

Cross-context projections and integrations may be eventually consistent.

Security-critical authorization must not rely on an unverified stale projection where authoritative state is required.

### PIR-076 — Failure Recovery

Integration failures must be observable and recoverable through retry, dead-letter handling, and reconciliation mechanisms as defined by the integration standard.

---

## 11. Audit and Security Rules

### PIR-077 — Security-Sensitive Changes Are Audited

Security-sensitive operations must generate appropriate audit evidence.

### PIR-078 — Actor Attribution

Security events must identify the actor and relevant identity context whenever available.

System-initiated operations must identify the responsible system actor.

### PIR-079 — Audit Integrity

Audit records must not be casually modified or deleted through ordinary business workflows.

### PIR-080 — No Secret Logging

Passwords, authentication tokens, signing keys, recovery secrets, and other sensitive credentials must not be written to logs or audit records.

### PIR-081 — Correlation

Security-sensitive operations should preserve correlation and trace identifiers to support investigation across application boundaries.

### PIR-082 — Data Minimization

Customer data and personal information must not be copied into Platform IAM without a documented need.

### PIR-083 — Failure Visibility

Authorization failures and security-sensitive integration failures must be observable without exposing sensitive internal details to unauthorized callers.

---

## 12. Rule Enforcement Responsibilities

Rules must be enforced at the appropriate architectural layer.

| Rule Category | Primary Enforcement |
|---|---|
| Identity eligibility | Identity and application services |
| Role and permission integrity | Domain and application layer |
| Assignment authority | Authorization policies and application workflows |
| Scope validation | Authorization handlers and application services |
| Delegation limits | Domain rules and application workflows |
| Customer-data request approval | Application workflow and domain |
| Grant validity | Domain, application authorization, and security boundary |
| Emergency access | Emergency workflow and authorization boundary |
| Database uniqueness and referential integrity | Database constraints |
| Audit population | Centralized audit infrastructure and application workflows |
| Integration reliability | Outbox, Inbox, and background processing |
| HTTP response and status mapping | Presentation layer |

No single layer should be assumed to enforce every rule.

Database constraints protect persistence integrity but do not replace application authorization.

HTTP endpoint checks do not replace domain invariants or application-level authorization.

---

## 13. Rule-to-Document Traceability

| Subject | Primary Reference |
|---|---|
| Platform IAM requirements | Platform IAM SRS |
| Entity definitions and aggregate boundaries | Platform IAM Domain Model |
| State transitions | Platform IAM Lifecycle |
| Permission names and role matrix | Platform IAM Authorization Catalog |
| Security controls | Platform IAM Security Model |
| HTTP operations | Platform IAM API Contract |
| Persistence constraints | Platform IAM Data Model |
| Cross-module contracts | Platform IAM Integration Contracts |
| Implementation sequencing | Platform IAM Implementation Plan |
| Verification scenarios | Platform IAM Testing Strategy |

This document is a consolidated business-rule index, not a substitute for the detailed definitions in those documents.

---

## 14. Maintenance Rules

Update this document when:

- A business invariant is introduced, changed, or retired.
- An authorization workflow changes.
- Delegation or approval policy changes.
- Customer-data or emergency-access rules change.
- A security-related business restriction changes.

When a rule changes, update its authoritative source document as well.

Avoid maintaining contradictory copies of the same rule across documents.

---

## 15. Version History

| Version | Status | Description |
|---|---|---|
| 0.1 | Initial Reference | Establishes the consolidated Platform IAM business rules. |

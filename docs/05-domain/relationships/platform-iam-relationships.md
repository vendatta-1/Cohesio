# Platform IAM — Domain Relationships

**Document ID:** COH-REL-PLATFORM-IAM
**Version:** 0.1
**Status:** Initial Reference
**Bounded Context:** Platform IAM
**System:** Cohesio

---

## 1. Purpose

This document describes the relationships between the principal Platform IAM domain concepts.

It provides a focused reference for:

- Relationship ownership.
- Cardinality.
- Aggregate boundaries.
- Cross-context references.
- Lifecycle implications.
- Referential integrity expectations.

It complements:

- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/08-data/platform-iam-data-model.md`

The domain model remains authoritative for the complete conceptual model. The data model remains authoritative for database relationships and constraints.

---

## 2. Relationship Principles

Platform IAM relationships follow these principles:

1. Every domain relationship must have an explicit ownership meaning.
2. Aggregate boundaries must not be bypassed through direct object mutation.
3. Cross-aggregate relationships should normally be represented by identifiers.
4. Cross-module references do not transfer data ownership.
5. Role assignments are explicit records, not properties of an operator.
6. Authorization must be evaluated using the current server-side state.
7. A request and its resulting authorization are distinct concepts.
8. Security evidence must remain traceable to the operation that produced it.
9. Missing, ambiguous, or inconsistent authorization relationships must fail closed.

---

## 3. Platform Operator Relationships

### 3.1 Operator and Role Assignment

**Relationship:** One Platform Operator may have multiple Role Assignments.

**Cardinality:**

- Platform Operator: 1
- Role Assignments: 0..N

Each Role Assignment identifies one actor and one role within one defined scope.

An operator's effective permissions are derived from applicable active assignments and their associated role permissions.

An operator does not receive permissions merely because an account exists.

### 3.2 Operator and Authorization Delegation

An operator may act as:

- The delegating actor.
- The receiving actor.

A delegation identifies both participants and the limits of the authority being delegated.

The delegating actor must possess sufficient authority to delegate the requested capability.

Delegation does not automatically create unrestricted role assignments.

### 3.3 Operator and Security Events

Security events may reference an operator as:

- Initiating actor.
- Affected actor.
- Approving actor.
- Reviewing actor.

Security events must retain enough contextual information to identify the relevant identity context and operation.

---

## 4. Role and Permission Relationships

### 4.1 Platform Role and Permission

**Relationship:** Many-to-many through Role Permission.

**Cardinality:**

- One Platform Role: 0..N Permission associations.
- One Permission: 0..N Role associations.

A role represents a named permission collection.

A permission represents an individual capability.

The relationship must be explicitly persisted or represented by an equivalent controlled catalog mechanism.

Duplicate associations are prohibited.

### 4.2 Role and Role Assignment

**Relationship:** One Platform Role may be referenced by multiple Role Assignments.

**Cardinality:**

- Platform Role: 1
- Role Assignments: 0..N

A Role Assignment references one Platform Role.

Deactivating or retiring a role must not silently rewrite historical assignment evidence.

The authorization evaluation process must reject assignments that are no longer valid under the role's lifecycle or governance rules.

### 4.3 Permission and Authorization Evaluation

Permissions are evaluated through the relationship:

`Actor → Role Assignment → Role → Permission`

The evaluation also considers:

- Assignment status.
- Role status.
- Scope.
- Delegation restrictions where applicable.
- Target resource context.
- Applicable security policies.

The existence of a permission in a role is not sufficient by itself to authorize an operation.

---

## 5. Scope Relationships

Platform IAM recognizes distinct authorization scopes.

These include:

- Platform.
- Tenant.
- Academy.
- Branch.
- Resource, where explicitly supported.

The actual permitted scope types for each operation are defined in the authorization catalog.

### 5.1 Platform Scope

Platform scope applies to Cohesio-wide administrative capabilities.

Platform-scoped assignments must not be interpreted as ordinary customer memberships.

### 5.2 Tenant Scope

Tenant scope identifies a specific customer organization.

A Tenant-scoped assignment applies only to the permitted Tenant context and operations.

### 5.3 Academy Scope

Academy scope identifies an Academy belonging to a Tenant.

An Academy reference must be validated against its owning Tenant.

### 5.4 Branch and Resource Scope

Branch and Resource scopes are supported only where explicitly defined by the relevant authorization policy.

They must not be accepted generically merely because the scope representation can store an identifier.

### 5.5 Scope hierarchy

The conceptual hierarchy is:

`Platform → Tenant → Academy → Branch → Resource`

This hierarchy does not mean that a parent assignment automatically grants all child permissions.

Scope inheritance must be explicitly defined by the authorization policy.

No implicit cross-Tenant or cross-Academy inheritance is allowed.

---

## 6. Authorization Delegation Relationships

A delegation links:

- One delegating actor.
- One receiving actor.
- One or more permitted capabilities or roles.
- One or more allowed scopes.
- A validity period.
- A lifecycle state.

A delegation may reference an originating role assignment or another authorized source of authority where required by the implementation model.

The delegation must not create a circular or unlimited chain of authority.

The receiving actor's effective authority must remain within the intersection of:

1. The delegator's delegable authority.
2. The delegation's explicit restrictions.
3. The receiving actor's applicable identity and scope constraints.
4. Current security policy.

Revocation or expiration of a delegation must prevent future use of that delegated authority.

---

## 7. Customer Data Access Relationships

Customer-data access is an explicitly governed relationship between a Platform Operator and a specific customer academic-data boundary.

It is not ordinary role assignment.

### 7.1 Customer Data Access Request

A request identifies:

- Requesting Platform Operator.
- Target Tenant.
- Target Academy.
- Requested purpose.
- Requested operations.
- Requested data boundaries.
- Requested validity period.
- Approval workflow.

Each request targets one Tenant and one Academy for academic-data access.

### 7.2 Request and Grant

**Relationship:** One approved Customer Data Access Request may produce one or more grants only where the approved access model explicitly permits grant partitioning.

The default initial implementation should produce one grant per approved request.

A request and a grant are separate aggregate roots.

The request records the approval workflow.

The grant records the actual authorization.

An unapproved, rejected, cancelled, or expired request cannot authorize access.

### 7.3 Customer Data Access Grant

A grant identifies:

- Originating request.
- Authorized operator or explicitly approved recipients.
- Tenant.
- Academy.
- Permitted operations.
- Permitted data boundaries.
- Effective period.
- Grant state.

The grant must not broaden the request's approved scope.

A grant cannot authorize access to another Academy simply because that Academy belongs to the same Tenant.

### 7.4 Grant and Access Usage

One grant may have multiple access-usage records.

Usage evidence should identify:

- Grant.
- Actor.
- Operation.
- Target context.
- Timestamp.
- Outcome where available.
- Correlation or trace reference.

Access-usage records are evidence, not new authorization grants.

Revocation or expiration prevents future use but does not erase historical usage evidence.

---

## 8. Emergency Access Relationships

Emergency access is separate from ordinary customer-data access and normal role assignment.

### 8.1 Emergency Access Request

An Emergency Access Request identifies:

- Requesting operator.
- Emergency justification.
- Target Tenant and Academy where customer academic data is involved.
- Requested operations.
- Requested access boundaries.
- Required decision or activation procedure.

### 8.2 Request and Authorization

An Emergency Access Request is not an active authorization.

An Emergency Access Authorization is created only through the approved emergency procedure.

The authorization identifies:

- Originating request.
- Authorized operator.
- Target context.
- Permitted operations.
- Access boundaries.
- Activation time.
- Expiration time.
- Required approval or activation evidence.

### 8.3 Authorization and Review

An emergency authorization must be associated with:

- Security audit evidence.
- Access-usage evidence.
- Post-access review requirements.

An expired or revoked emergency authorization cannot authorize new access.

Emergency access must not silently become an ordinary role assignment.

---

## 9. Approval Relationships

Approval records are associated with the workflow requiring a decision.

Examples include:

- Privileged role assignment.
- Delegation.
- Customer-data access request.
- Emergency access request.

An approval record must identify:

- The subject of the decision.
- The decision maker.
- The decision.
- The decision timestamp.
- Required justification.
- Relevant approval policy or workflow reference.

Approval records must be traceable to their originating request or operation.

An approval record does not independently authorize access unless the corresponding workflow has successfully completed and created the required authorization entity.

---

## 10. Cross-Context Relationships

Platform IAM references customer entities owned by other contexts.

### 10.1 Tenant

Tenant is owned by the Tenancy bounded context.

Platform IAM may reference Tenant identifiers for:

- Tenant-scoped assignments.
- Customer administration.
- Customer-data access governance.
- Emergency access governance.

Platform IAM does not own Tenant lifecycle.

### 10.2 Academy

Academy is owned by the Tenancy bounded context.

Platform IAM may reference Academy identifiers for:

- Academy-scoped assignments where supported.
- Customer academic-data access.
- Emergency access.
- Customer context validation.

For customer academic-data access, Tenant and Academy identifiers are both mandatory.

The Academy must belong to the specified Tenant.

### 10.3 Subscription and Service State

Subscription and service availability are owned by Subscription & Billing and relevant provisioning workflows.

Platform IAM may consume explicit state information to enforce applicable access policies.

Platform IAM must not become the source of truth for subscription status.

### 10.4 Customer Academic Data

Customer academic records are owned by the relevant Academy modules and Academy database.

Platform IAM authorizes controlled access but does not own or duplicate those records.

Access should be performed through approved application boundaries and audited operations.

---

## 11. Integration and Persistence Relationships

Cross-module interactions use explicit contracts.

The following rules apply:

- No direct cross-module repository access.
- No direct mutation of another module's tables.
- No distributed ACID transaction.
- Use integration events and explicit application contracts.
- Persist Outbox messages atomically with local state changes.
- Process incoming messages idempotently through Inbox or equivalent deduplication.
- Reconcile failed or delayed projections and integrations.

A cross-context identifier is a reference, not proof of authorization.

The receiving module must validate the request under its own ownership and security rules.

---

## 12. Relationship Integrity Rules

The following conditions must be enforced:

1. Every Role Assignment references one valid actor and one valid role.
2. Every Role Permission association references one valid role and permission.
3. Every scoped assignment has a valid scope type and identifier.
4. Every Academy context used in a customer access workflow belongs to its specified Tenant.
5. Every delegation has identifiable delegating and receiving actors.
6. Every delegation is constrained by the delegator's authority.
7. Every Customer Data Access Grant references an approved request.
8. Every Customer Data Access Grant identifies both Tenant and Academy.
9. Every Emergency Access Authorization references a valid emergency workflow.
10. Every active privileged authorization has a defined effective period or explicit lifecycle policy.
11. Revoked or expired authorizations cannot be used for new operations.
12. Approval and usage evidence remains traceable to its originating workflow.

---

## 13. Related Documents

- `docs/05-domain/platform-iam-domain-model.md`
- `docs/05-domain/platform-iam-lifecycle.md`
- `docs/05-domain/entity/platform-iam-entity-and-database-reference.md`
- `docs/02-requirements/modules/platform-iam-srs/current/platform-iam-srs.md`
- `docs/03-architecture/platform-iam-architecture.md`
- `docs/03-architecture/platform-iam-integration-contracts.md`
- `docs/06-security/platform-iam-security-model.md`
- `docs/06-security/platform-iam-authorization-catalog.md`
- `docs/08-data/platform-iam-data-model.md`

---

## 14. Maintenance Rules

Update this document when:

- An aggregate relationship changes.
- A relationship's cardinality changes.
- Scope semantics change.
- A cross-context ownership boundary changes.
- A new authorization workflow introduces a material relationship.

Do not copy detailed database constraints or lifecycle procedures into this document.

---

## 15. Version History

| Version | Status | Description |
|---|---|---|
| 0.1 | Initial Reference | Establishes the Platform IAM relationship reference. |

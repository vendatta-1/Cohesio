# ADR-0018: Explicit and Controlled Customer Data Access

**Status:** Accepted  
**Date:** 2026-12-11  
**Decision Owners:** Cohesio Architecture  
**Related Module:** Platform IAM

---

## 1. Context

Cohesio operates independently isolated Academy databases.

Platform operators may need limited customer-data access for support, incident investigation, and authorized recovery.

However, platform operator identity and platform administration permissions must not automatically grant access to customer academic records.

The platform needs an enforceable mechanism that respects Academy data ownership and existing module boundaries.

## 2. Decision

Customer academic data access requires an explicit Customer Data Access Grant or a separate Emergency Access Authorization.

Each authorization must identify:

- The requesting operator.
- Target Tenant.
- Target Academy.
- Resource boundary.
- Permitted operations.
- Business justification.
- Approval authority where required.
- Effective period.
- Mandatory expiration.

Authorization must be checked at the point of use.

## 3. Enforcement

The preferred initial architecture is an application-level customer-data access gateway.

The gateway validates the authorization and routes permitted operations through a trusted internal access boundary.

The Academy Data Plane validates the trusted authorization context before executing an operation.

The authorization context must be bound to the target Academy, grant, resource boundary, operation, and validity period.

## 4. Restrictions

- Platform Operators do not receive ordinary direct Academy database credentials.
- A grant does not create an Academy IAM identity or membership.
- A grant does not transfer customer-data ownership.
- A grant does not authorize unrelated resources.
- Expired and revoked grants cannot be reused.
- Arbitrary SQL execution is not part of ordinary support access.
- Emergency access does not bypass authentication or auditing.

## 5. Audit

Every privileged customer-data access operation must be auditable.

Audit records must identify the operator, grant or emergency authorization, target, operation, timestamp, outcome, and correlation context where applicable.

Audit infrastructure must protect records from unauthorized modification or deletion.

## 6. Consequences

### Positive

- Customer-data access is explicit and limited.
- Academy ownership remains intact.
- Support access becomes auditable.
- Revocation and expiration can be enforced.
- Direct database access is avoided.

### Negative

- Requires trusted Control Plane-to-Academy integration.
- Requires revocation propagation or online grant validation.
- Requires carefully defined data-access operations.
- Adds implementation and operational complexity.

These costs are accepted to preserve customer isolation and least privilege.

## 7. Alternatives Rejected

### Implicit access through Platform Administrator

Rejected because administrative authority over SaaS metadata is not equivalent to authority over customer academic content.

### Direct database access

Rejected because it bypasses module business rules and application-level access controls.

### Unrestricted support impersonation

Rejected because it obscures operator accountability and may expose more customer information than necessary.

### Permanent emergency administrator role

Rejected because emergency access must remain temporary and purpose-bound.

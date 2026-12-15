# ADR-0017: Platform IAM Identity and Authorization Boundary

**Status:** Accepted  
**Date:** 2026-12-11  
**Decision Owners:** Cohesio Architecture  
**Related Module:** Platform IAM

---

## 1. Context

Cohesio has three independent identity contexts:

- Platform IAM for Cohesio operators.
- Tenant Administration IAM for customer administrators.
- Academy IAM for users of individual Academies.

Platform IAM operates within the Control Plane and protects platform-level administration.

Sharing authentication identities or authorization assignments across these contexts would create unnecessary privilege escalation and identity-boundary risks.

Platform operators may occasionally need access to customer-owned information to resolve support cases, investigate incidents, or perform authorized recovery.

Ordinary platform administration must not automatically grant access to customer academic records.

## 2. Decision

Cohesio adopts an independent Platform IAM bounded context with:

1. A dedicated Platform Operator identity population.
2. ASP.NET Core Identity as the initial authentication foundation.
3. Platform-specific roles and explicit permissions.
4. Scoped role assignments.
5. Explicit authorization delegation.
6. Server-side authorization evaluation.
7. Separate Customer Data Access Grants.
8. Separate emergency access authorization.
9. Reliable security-event and audit integration.

Platform IAM shall remain independent of Tenant Administration IAM and Academy IAM.

## 3. Identity Ownership

Platform IAM owns Platform Operator identity lifecycle and platform authorization state.

ASP.NET Core Identity owns authentication-specific credentials and security mechanisms.

Tenant Administration IAM and Academy IAM retain their independent identity stores and authorization models.

A person having identities in multiple contexts does not imply shared credentials, roles, permissions, or sessions.

## 4. Authorization Decision

Platform authorization shall use contextual, scoped RBAC.

A role assignment alone does not guarantee authorization.

The system must validate:

- Operator state.
- Assignment state.
- Role state.
- Permission.
- Scope.
- Target resource ownership.
- Applicable business policies.
- Additional privileged access requirements.

Current server-side authorization state is authoritative for sensitive operations.

## 5. Customer Data Access Decision

Platform Operators do not receive implicit access to customer academic data.

Customer data access requires a separate grant identifying:

- Operator.
- Tenant.
- Academy.
- Resource boundary.
- Permitted operations.
- Business justification.
- Approval.
- Effective period and expiration.

Access must be enforced at the point of use through a controlled application-level boundary.

Platform Operators must not receive direct Academy database credentials as part of ordinary support access.

## 6. Emergency Access Decision

Emergency access is a separate, temporary authorization mechanism.

It must:

- Require documented justification.
- Identify a specific target and resource boundary.
- Expire automatically.
- Be auditable.
- Support immediate revocation.
- Require post-event review.

Emergency access must not become a permanent role or unrestricted authorization bypass.

## 7. Consequences

### Positive

- Clear identity separation.
- Reduced privilege escalation risk.
- Explicit customer-data access.
- Stronger accountability.
- Consistent scoped authorization.
- Independent operator lifecycle management.
- Controlled emergency procedures.

### Negative

- More authorization workflows.
- Additional enforcement complexity across Control Plane and Academy Data Plane.
- More careful session and revocation handling.
- Additional audit and operational requirements.

These costs are accepted because platform operator access is security-sensitive.

## 8. Alternatives Rejected

### Shared identity store for all contexts

Rejected because platform operators, Tenant administrators, and Academy users have different ownership, security, and lifecycle requirements.

### Global administrator role

Rejected because a broad role would encourage implicit cross-context privileges.

### Customer academic data access through platform administrator role

Rejected because platform administration and customer-data access are separate business purposes.

### Direct database credentials for support operators

Rejected because direct database access bypasses application-level authorization and business invariants.

### Emergency access as permanent elevated role

Rejected because emergency authorization must be temporary, explicit, and independently auditable.

## 9. Related Decisions

- ADR-0003: Separated Platform and Academy IAM.
- ADR-0004: Authorization Foundation.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
- ADR-0010: IAM and People Integration.

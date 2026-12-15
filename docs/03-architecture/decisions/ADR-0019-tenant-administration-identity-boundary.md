# ADR-0019: Tenant Administration Identity Boundary

**Status:** Accepted  
**Date:** 2026-12-13  
**Decision Owners:** Cohesio Architecture  
**Decision Scope:** Identity and Access Management  
**Related Modules:** Platform IAM, Tenant Administration IAM, Academy IAM, Tenancy

---

## 1. Context

Cohesio operates as a multi-tenant SaaS platform.

Its security model contains three distinct identity populations:

1. Platform operators employed by or authorized to operate Cohesio.
2. Tenant administrators responsible for managing customer organizations.
3. Academy users who access the independent learning environments operated by individual Academies.

Although these identities interact with the same product, they serve different purposes and operate under different trust boundaries.

Combining them into one identity population would create unnecessary coupling between platform operations, customer administration, and Academy-level academic activities.

The architecture therefore needs an explicit decision defining:

- Where Tenant administrator identities are managed.
- How they authenticate.
- How their memberships and permissions are represented.
- Whether Tenant administrators share Academy accounts.
- How Tenant administrators initiate Academy administrator provisioning.
- How identity and authorization boundaries are enforced.

ASP.NET Core Identity has been selected as the initial identity infrastructure.

---

## 2. Decision Drivers

The decision is based on the following requirements:

- Strict separation between Cohesio operators and customer administrators.
- Independent Academy identity populations.
- No automatic inheritance of privileges across identity contexts.
- Tenant administrators may manage multiple Academies belonging to their Tenant.
- Tenant administration must remain available independently of individual Academy user accounts.
- Academy users must remain independent of Control Plane identities.
- Identity credentials must have a clear ownership boundary.
- Authentication and authorization state must not be confused.
- The architecture must support future identity federation without requiring shared user storage.
- The initial implementation must remain practical within a Modular Monolith.

---

## 3. Decision

Cohesio SHALL maintain three independent identity contexts.

### 3.1 Platform IAM

Platform IAM manages Cohesio operators.

Responsibilities:

- Platform operator accounts.
- Platform authentication.
- Platform roles and permissions.
- Platform-scoped authorization.
- Privileged operational access.
- Customer data access grants.
- Emergency access authorization.
- Platform security auditing.

Platform IAM operates within the Control Plane.

### 3.2 Tenant Administration IAM

Tenant Administration IAM manages customer-side Tenant administrators.

Responsibilities:

- Tenant administrator accounts.
- Tenant memberships.
- Tenant-scoped roles and permissions.
- Academy-scoped administrative assignments.
- Administrative delegation.
- Tenant administrator invitations.
- Requests to provision Academy administrators.
- Tenant administration security policies.
- Tenant administrative auditing.

Tenant IAM operates within the Control Plane.

Tenant administrator accounts MUST remain separate from Platform Operator accounts.

A Tenant administrator MUST NOT become a Platform Operator through Tenant membership or role assignment.

### 3.3 Academy IAM

Academy IAM manages users inside an individual Academy.

Responsibilities:

- Academy-local accounts.
- Academy authentication.
- Academy credentials.
- Academy roles and permissions.
- Academy-local invitations.
- Academy-local account lifecycle.
- Academy authorization policies.

Each Academy maintains its own identity population and security boundary.

An Academy account MUST NOT automatically become a Tenant administrator account.

---

## 4. Identity Population Separation

The following boundaries are mandatory:

| Concern | Platform IAM | Tenant IAM | Academy IAM |
|---|---|---|---|
| Identity population | Platform operators | Tenant administrators | Academy users |
| Data plane | Control Plane | Control Plane | Academy Data Plane |
| Identity infrastructure | ASP.NET Core Identity | ASP.NET Core Identity | ASP.NET Core Identity |
| Credential ownership | Platform IAM | Tenant IAM | Academy IAM |
| Roles and permissions | Platform IAM | Tenant IAM | Academy IAM |
| Authorization scope | Platform, Tenant, Academy, Resource | Tenant, Academy, Resource | Academy-defined scopes |
| Administrative purpose | Operate Cohesio | Manage customer organization | Operate Academy |
| Academy credentials | No | No | Yes |

Each identity context MUST have:

- Independent Identity configuration.
- Independent identity persistence boundaries.
- Independent authentication configuration.
- Independent authorization policies.
- Explicit identity ownership.

The initial deployment MAY use the same database server for Control Plane persistence, but Platform IAM and Tenant IAM MUST NOT share an Identity user store.

Academy IAM MUST use its own Academy database.

---

## 5. Tenant Account and Membership Separation

Tenant Account and Tenant Membership SHALL be separate concepts.

A Tenant Account represents the authenticated administrative identity.

A Tenant Membership represents the relationship between that identity and a specific Tenant.

This separation allows:

- Membership suspension without deleting the account.
- Independent membership revocation.
- Different administrative permissions across Tenants.
- Explicit Tenant context selection.
- Auditable membership lifecycle.
- Potential support for one Tenant Account belonging to multiple Tenants.

The initial domain model supports multiple Tenant Memberships per Tenant Account.

However, whether multi-Tenant membership is a required product capability remains an explicit open product decision. Implementation MUST NOT silently assume that cross-Tenant membership grants any shared authorization.

Every request MUST establish its Tenant context and validate the corresponding active membership.

---

## 6. Academy Administrator Provisioning

Tenant administrators MAY request the creation of an Academy-local administrator invitation when authorized.

The workflow SHALL preserve the following ownership:

1. Tenant IAM authenticates the Tenant administrator.
2. Tenant IAM verifies membership, permission, scope, and Tenant–Academy ownership.
3. Tenant IAM creates a provisioning request.
4. The request is delivered to the target Academy IAM.
5. Academy IAM validates the request against its own policy.
6. Academy IAM creates the Academy-local invitation.
7. Academy IAM manages acceptance and account creation.
8. The result is reported to Tenant IAM.

Tenant IAM MUST NOT:

- Create Academy-local identity accounts.
- Store Academy credentials.
- Assign Academy roles directly.
- Bypass Academy invitation policies.
- Use Tenant administrator credentials to authenticate as an Academy user.

A successful Tenant provisioning request means the request was accepted for processing or an Academy invitation was created, depending on the reported workflow state. It does not mean the recipient has accepted the invitation or activated an Academy account.

---

## 7. Authentication and Authorization

Authentication establishes identity within one identity context.

Authorization is evaluated separately within that context.

The system MUST NOT assume:

- Platform authentication implies Tenant administrative access.
- Tenant authentication implies Academy access.
- Academy authentication implies Tenant administrative access.
- An email address shared across identity populations represents one shared account.
- A role in one context grants a role in another context.

Each context MUST validate its own account state and authorization assignments.

JWT claims or other authentication tokens MAY carry identity and context references, but current server-side authorization state remains authoritative.

Cross-context operations MUST use explicit integration contracts and authorization checks.

---

## 8. Consequences

### 8.1 Positive Consequences

- Clear ownership of credentials and account lifecycle.
- Reduced risk of privilege escalation across security contexts.
- Independent Academy identity populations.
- Tenant administration remains independent of Academy account lifecycle.
- Platform operations remain separated from customer administration.
- Future SSO and identity federation can be introduced through explicit integrations.
- Each context can evolve its authorization policies independently.

### 8.2 Negative Consequences

- More than one identity configuration and persistence boundary must be maintained.
- Users who operate in multiple contexts may need separate accounts or explicit federation.
- Cross-context workflows require integration contracts.
- Administrative provisioning requires asynchronous coordination.
- Account recovery and security policies must be managed separately.
- Reporting across identity contexts requires carefully designed projections.

These costs are accepted because identity isolation is a core SaaS security requirement.

---

## 9. Rejected Alternatives

### 9.1 One Shared Identity Population

Rejected because platform operators, Tenant administrators, and Academy users have different trust levels, administrative responsibilities, and lifecycle requirements.

A shared user store would increase coupling and the risk of accidental privilege inheritance.

### 9.2 Tenant Administrators as Platform Operators

Rejected because customer administrators are not Cohesio operators.

Customer administration must not depend on Platform IAM privileges.

### 9.3 Tenant Administrators as Academy Users

Rejected because Tenant administration belongs to the Control Plane, while Academy accounts belong to individual Academy Data Planes.

A Tenant administrator may not have an Academy account at all.

### 9.4 One Global Academy User Account

Rejected because each Academy owns its identity population and operational data.

The same person may have independent accounts in different Academies.

### 9.5 Direct Academy Account Creation by Tenant IAM

Rejected because it would violate Academy IAM ownership and bypass Academy-local security policies.

Tenant IAM may initiate provisioning but cannot create Academy identities.

---

## 10. Implementation Constraints

The implementation MUST:

1. Maintain independent Identity user stores for Platform IAM and Tenant IAM.
2. Maintain Academy-local Identity persistence.
3. Prevent shared credential repositories across contexts.
4. Use explicit authentication schemes and authorization policies.
5. Resolve Tenant Membership before Tenant authorization.
6. Validate Academy ownership through Tenancy.
7. Use Academy IAM contracts for Academy administrator provisioning.
8. Keep provisioning idempotent and auditable.
9. Avoid direct cross-module database access.
10. Preserve the possibility of future identity federation without merging identity ownership.

---

## 11. Related Decisions and Documents

- ADR-0003: Separated Platform and Academy IAM.
- ADR-0004: Authorization Foundation.
- ADR-0006: Three Identity Contexts.
- ADR-0007: Scoped Role Assignments.
- ADR-0017: Platform IAM Identity and Authorization Boundary.
- ADR-0018: Explicit Customer Data Access.
- Tenant Administration IAM SRS.
- Tenant IAM Domain Model.
- Tenant IAM Architecture.
- Tenant IAM Integration Contracts.
- Platform IAM Architecture.
- Tenancy Domain Model.

---

## 12. Review Conditions

This decision may be revisited if:

- Enterprise identity federation becomes a required capability.
- A unified identity provider is introduced without merging authorization ownership.
- Tenant administration moves to a separately deployed service.
- The product requires a different identity architecture.

Any revision MUST preserve explicit trust boundaries and prevent implicit privilege inheritance across identity contexts.

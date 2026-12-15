# ADR-0021: Academy-Local Identity and Account Ownership

**Status:** Accepted  
**Date:** 2026-12-13  
**Decision Owners:** Cohesio Architecture  
**Bounded Context:** Academy IAM  
**Related Documents:**
- `docs/03-architecture/architecture-overview.md`
- `docs/03-architecture/saas-operating-model.md`
- `docs/03-architecture/iam-module-boundaries.md`
- `docs/03-architecture/academy-iam-architecture.md`
- `docs/03-architecture/academy-iam-integration-contracts.md`
- `docs/05-domain/academy-iam-domain-model.md`
- `docs/05-domain/people-domain-model.md`
- `docs/04-architecture-decisions/ADR-0003-separated-platform-and-academy-iam.md`
- `docs/04-architecture-decisions/ADR-0006-three-identity-contexts.md`

---

## 1. Context

Cohesio operates as a multi-tenant educational SaaS platform.

Each Academy represents an independently isolated educational environment with its own:

- Users and accounts.
- Authentication credentials.
- Account lifecycle.
- Memberships.
- Roles and permissions.
- Authorization assignments.
- People records and specialized profiles.
- Academic and operational data.

A Tenant may own multiple Academies. A Person may participate in different Academies, potentially using the same email address.

The platform must support this isolation without forcing every Academy user into a global identity system.

The architecture also distinguishes three identity contexts:

1. Platform IAM for Cohesio operators.
2. Tenant Administration IAM for customer-side Tenant administrators.
3. Academy IAM for users operating within an individual Academy.

These contexts have different ownership, security boundaries, and operational responsibilities.

A shared global identity database would create unnecessary coupling between otherwise independent Academies and could introduce unintended cross-Academy account relationships.

## 2. Decision Drivers

The decision is driven by:

- Strong Academy data isolation.
- Independent account lifecycle and credential management.
- Independent security and authentication policies.
- Support for the same email address in different Academies.
- No implicit cross-Academy identity or access.
- Independent Academy database backup and restoration.
- Clear module ownership.
- Ability to evolve toward dedicated Academy infrastructure.
- Avoiding a central identity dependency for ordinary Academy authentication.

## 3. Decision

Every Academy MUST own its own identity persistence and authentication state.

Academy IAM is the authoritative owner of Academy-local:

- Accounts.
- Credentials.
- Authentication state.
- Memberships.
- Roles.
- Permissions.
- Role assignments.
- Authorization delegations.
- Authentication sessions and related security state.

These records MUST be persisted within the corresponding Academy database.

The same person may have independent accounts in multiple Academies.

An account in Academy A MUST NOT automatically establish an account, membership, or authorization in Academy B.

### 3.1 Academy Account Identity

The authoritative account identity is scoped to its Academy.

The effective identity reference is:

`(AcademyId, AcademyUserId)`

`AcademyUserId` is unique within its Academy identity store. The composite reference MUST be used when an account is referenced outside that Academy database.

A bare `AcademyUserId` MUST NOT be assumed globally unique.

### 3.2 Credential Isolation

Each Academy independently owns:

- Password hashes.
- Password policies.
- MFA enrollment and secrets.
- Recovery mechanisms.
- Authentication sessions.
- Lockout state.
- Account suspension and deactivation.

Credentials MUST NOT be shared between Academy databases.

A password change in one Academy MUST NOT change credentials in another Academy.

Authentication in one Academy MUST NOT authenticate the user in another Academy.

### 3.3 Email Address Semantics

Email addresses are not global account identifiers.

The same email address MAY be registered in multiple Academies.

Uniqueness rules for login identifiers are enforced within the relevant Academy identity store.

Email verification in one Academy MUST NOT automatically verify the same address in another Academy.

Public registration responses MUST NOT disclose whether an email address already exists in an Academy.

Secure administrative invitation workflows MAY identify and reuse an existing account within the same Academy after appropriate verification.

### 3.4 Account and Person Separation

Academy IAM owns the account and its authentication lifecycle.

People owns:

- Person.
- StudentProfile.
- InstructorProfile.
- PersonAccountLink.

An Academy account is not a Person record.

A Person may exist without an Academy account.

An account may exist before a Person is created or associated.

Within an Academy, the established identity model permits one active account association per Person and one active Person association per account, subject to the People module's lifecycle and identity-resolution rules.

Academy IAM MUST NOT store People-owned profiles or directly modify People persistence.

### 3.5 Role Independence

Roles are assigned independently within each Academy.

A Student role in one Academy has no authority in another Academy.

Student and Instructor roles MAY coexist on the same Academy account.

Adding an Instructor role MUST NOT automatically remove an existing Student role.

Role assignments MUST retain their lifecycle and historical audit information.

### 3.6 Control Plane Directory

The Control Plane MAY maintain an AcademyUserDirectory projection for approved central reporting and operational management.

The projection:

- Is not an authentication authority.
- Is not an authorization authority.
- Does not own Academy account lifecycle.
- MUST NOT contain credentials or authentication secrets.
- Uses `(AcademyId, AcademyUserId)` as its identity.
- Is eventually consistent with the Academy source of truth.

Failure or delay in projection synchronization MUST NOT affect local Academy authentication or authorization.

## 4. Consequences

### 4.1 Positive Consequences

- Academies remain independent identity security boundaries.
- Academy authentication does not depend on a global user database.
- Same-email accounts can exist independently.
- Account suspension or deletion in one Academy does not automatically affect another.
- Academy databases can be backed up and restored independently.
- Academy-specific authentication policies can evolve independently.
- The architecture avoids implicit global identity correlation.
- Dedicated Academy infrastructure remains a possible future deployment model.

### 4.2 Negative Consequences

- A person may need separate credentials for different Academies.
- Password recovery must be performed separately in each Academy.
- Cross-Academy identity resolution is not automatic.
- Central reporting requires asynchronous projections.
- Support and account recovery workflows must identify the correct Academy.
- Multi-Academy users may experience separate login sessions.
- Account duplication across Academies is possible by design.

These consequences are accepted because independent Academy ownership and isolation are higher priorities than global login convenience.

## 5. Alternatives Considered

### 5.1 One Global Identity Database

All Academy users would authenticate through one global account database.

Rejected because it introduces a shared identity dependency and makes Academy-local account isolation more difficult.

It also encourages accidental assumptions that the same email address represents the same account everywhere.

### 5.2 One Global Account with Academy Memberships

A global account would have memberships in multiple Academies.

Rejected for the initial architecture because the user explicitly requires independent Academy credentials, account lifecycle, and identity ownership.

This model would also create a global identity dependency for otherwise independent Academy operations.

### 5.3 External Identity Provider for All Academies

All Academies would delegate authentication to one centralized identity provider.

Rejected for the initial architecture because it does not meet the requirement for independent Academy-local credential ownership.

An external provider may be evaluated later for optional federation, but it MUST NOT silently replace Academy IAM ownership.

### 5.4 Shared Database with Academy Discriminator

All Academy identity records would reside in one database, separated by Academy ID.

Rejected because logical filtering alone provides a weaker isolation boundary than independent Academy databases and increases the impact of incorrect tenant filtering.

## 6. Security Requirements

1. Academy context MUST be resolved through trusted server-side infrastructure.
2. Authentication MUST execute against the resolved Academy identity store.
3. A request MUST NOT select an arbitrary Academy database through client-controlled identifiers.
4. Account identifiers MUST be interpreted within their Academy context.
5. Cross-Academy authentication MUST be denied by default.
6. Cross-Academy authorization MUST be denied by default.
7. Email equality MUST NOT establish identity equivalence.
8. Password and MFA secrets MUST remain inside their owning Academy identity store.
9. Academy account state MUST be authoritative locally.
10. Directory projections MUST never grant access.
11. Platform and Tenant IAM credentials MUST NOT be accepted as Academy credentials without an explicitly designed federation mechanism.
12. Administrative support access MUST follow the separate audited customer-data-access model.

## 7. Operational Requirements

- Every Academy database MUST have independently managed Identity persistence.
- Academy migrations MUST support independent execution.
- Academy database restoration MUST preserve the identity consistency of that Academy.
- Database routing MUST use trusted Academy registration metadata.
- Academy identity events MUST include Academy identity context.
- Integration consumers MUST be idempotent.
- Academy identity operations MUST remain functional when the Control Plane directory projection is temporarily unavailable, provided trusted Academy routing and lifecycle checks remain available.
- Recovery procedures MUST identify the affected Academy explicitly.

## 8. Testing Requirements

The implementation MUST verify:

### Identity Isolation

- The same email address can exist in two different Academies.
- The same email address cannot violate the configured uniqueness policy within one Academy.
- A password change in one Academy does not affect another.
- Account suspension in one Academy does not suspend the other Academy account.
- An account ID from one Academy cannot authenticate against another Academy database.

### Context and Database Routing

- Client-supplied Academy identifiers cannot override trusted context.
- Requests cannot switch Academy databases after context establishment.
- Unknown or suspended Academies cannot perform ordinary authentication.
- An unavailable Academy database cannot trigger fallback to another Academy database.

### Authorization Isolation

- Roles from one Academy cannot authorize actions in another.
- Role assignments are evaluated only within the current Academy.
- A Student and Instructor role may coexist in one Academy.
- Adding an Instructor role does not remove Student history or permissions without an explicit authorized operation.

### People Integration

- A Person in one Academy cannot be associated with an account in another Academy.
- Same-email accounts in different Academies do not cause automatic Person merging.
- Removing an account association does not delete the Person.
- An account without a Person association remains valid where the workflow permits it.

### Directory Projection

- Directory records use composite Academy/account identity.
- Directory synchronization failure does not affect local authentication.
- Projection data contains no credentials or authentication secrets.
- Duplicate projection events do not create duplicate records.

## 9. Future Considerations

The following may be evaluated separately without changing the current ownership decision:

- Optional federated login.
- External enterprise identity providers.
- Single sign-on across explicitly affiliated Academies.
- Centralized user experience for people participating in multiple Academies.
- Dedicated Academy authentication infrastructure.
- Cross-Academy identity linking with explicit user consent and verified proof.

Any future federation mechanism MUST preserve Academy-local authorization, account lifecycle, and data isolation.

Federation MUST NOT imply automatic membership or permission inheritance.

## 10. Final Decision

Cohesio adopts independent Academy-local identity persistence.

Each Academy owns its accounts, credentials, memberships, roles, permissions, authentication state, and authorization lifecycle.

People owns Person records and profile composition.

The Control Plane may maintain a minimized directory projection but MUST NOT become the source of truth for Academy authentication or authorization.

This decision is mandatory for the initial Academy IAM implementation.

---

**End of ADR-0021**

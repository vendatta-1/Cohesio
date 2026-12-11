# Platform IAM — Software Requirements Specification

**Document ID:** COH-SRS-PLATFORM-IAM  
**Version:** 0.1  
**Status:** Initial Draft  
**Module:** Platform IAM  
**Bounded Context:** Platform Identity and Access Management  
**System:** Cohesio

---

## 1. Purpose

Platform IAM manages the identities, authentication, authorization, and privileged access of people who operate and maintain the Cohesio SaaS platform.

It protects the Cohesio Control Plane and provides controlled access to platform-level administrative capabilities.

Platform IAM is an independent identity context. It must not be treated as a shared identity system for customer Tenant administrators or Academy users.

## 2. Scope

### 2.1 In Scope

Platform IAM is responsible for:

- Platform operator accounts.
- Platform operator authentication.
- Account activation, suspension, and deactivation.
- Platform roles and permission definitions.
- Scoped role assignments.
- Administrative delegation.
- Privileged access authorization.
- Temporary customer-data access authorization.
- Authentication and authorization security events.
- Platform IAM audit history.
- Administrative session and credential security policies.
- Integration with platform administrative modules.

### 2.2 Out of Scope

The following responsibilities belong to other bounded contexts:

| Responsibility | Owner |
|---|---|
| Customer Tenant administrator identities | Tenant Administration IAM |
| Academy user accounts and credentials | Academy IAM |
| Academy-specific roles and permissions | Academy IAM |
| Person and specialized profiles | People |
| Tenant, Academy, and Branch lifecycle | Tenancy |
| Subscription plans, payments, and billing | Subscription and Billing |
| Academy academic records | Their respective Academy modules |
| Customer support case management | Support |
| Platform infrastructure provisioning | Infrastructure / Tenancy integration |

Platform IAM may authorize access to operations owned by these modules, but it does not own their business data or lifecycles.

## 3. Architectural Context

Cohesio maintains three independent identity contexts:

1. Platform IAM — Cohesio operators in the Control Plane.
2. Tenant Administration IAM — customer-side administrators in the Control Plane.
3. Academy IAM — users within an individual Academy.

These contexts must remain logically and security-wise separated.

A Platform Operator is not automatically:

- A Tenant administrator.
- An Academy user.
- A member of any customer organization.
- An authorized reader of customer academic records.

Platform IAM uses the Control Plane identity store and is initially implemented using ASP.NET Core Identity.

## 4. Terminology

| Term | Definition |
|---|---|
| Platform Operator | A person authorized to perform Cohesio platform operations. |
| Platform Account | The authentication identity of a Platform Operator. |
| Platform Role | A named collection of platform permissions. |
| Platform Permission | A specific platform operation that may be authorized. |
| Role Assignment | The association of an operator with a role and an explicit scope. |
| Scope | The boundary within which an authorization assignment is valid. |
| Privileged Access | Elevated access to sensitive operations or information. |
| Customer Data Access Grant | An explicit authorization allowing an operator to access specified customer data for a limited purpose and period. |
| Break-Glass Access | An exceptional emergency access process with strict controls and auditing. |
| Delegation | The authority to assign permitted roles and scopes to other operators. |

## 5. Actors

### 5.1 Platform Owner

A highly trusted operator responsible for the platform's highest-level administrative governance.

Responsibilities may include:

- Managing platform-level administrative assignments.
- Managing critical platform configuration.
- Authorizing exceptional administrative operations.
- Reviewing privileged access activity.

The Platform Owner must not be treated as an unrestricted bypass of authorization and auditing controls.

### 5.2 Platform Administrator

An operator responsible for routine platform administration.

Possible responsibilities:

- Managing Tenant and Academy administrative metadata.
- Managing platform configuration.
- Supervising provisioning operations.
- Managing operational settings.

The actual available operations depend on assigned permissions and scopes.

### 5.3 Platform Support Operator

An operator responsible for assisting customers and investigating reported problems.

Support responsibilities do not automatically grant access to customer academic records.

Access to customer data requires a separate, explicit authorization process.

### 5.4 Platform Operations Operator

An operator responsible for technical platform operations.

Possible responsibilities:

- Monitoring platform health.
- Investigating provisioning failures.
- Managing infrastructure-related operations.
- Executing authorized operational recovery procedures.

### 5.5 Security Operator

An operator responsible for security monitoring and investigation.

Possible responsibilities:

- Reviewing authentication events.
- Investigating suspicious administrative activity.
- Reviewing privileged access history.
- Managing security-related administrative procedures.

Security permissions must not automatically imply unrestricted access to customer academic content.

## 6. Functional Requirements

### 6.1 Platform Operator Identity

**PIAM-FR-001:** The system shall maintain a distinct Platform Operator identity.

**PIAM-FR-002:** Platform Operator accounts shall be stored in the Control Plane identity store.

**PIAM-FR-003:** Platform Operator accounts shall be independent of Tenant administrator and Academy user accounts.

**PIAM-FR-004:** A person may have identities in more than one identity context, but those identities and their authorization assignments shall remain independent.

**PIAM-FR-005:** Platform Operator accounts shall be created through an authorized administrative process.

**PIAM-FR-006:** Public customer registration shall never create a Platform Operator account.

**PIAM-FR-007:** The system shall maintain the account's security state and relevant lifecycle timestamps.

**PIAM-FR-008:** The system shall support account activation, suspension, deactivation, and reactivation subject to authorization.

**PIAM-FR-009:** Account deactivation shall not erase historical administrative actions or audit records.

**PIAM-FR-010:** Platform Operator identity records shall support administrative investigation without storing unnecessary personal information.

### 6.2 Authentication

**PIAM-FR-011:** Platform IAM shall use ASP.NET Core Identity as its initial identity-management foundation.

**PIAM-FR-012:** Platform authentication shall be isolated from Tenant Administration IAM and Academy IAM authentication.

**PIAM-FR-013:** The system shall support secure password-based authentication.

**PIAM-FR-014:** The system shall support multi-factor authentication.

**PIAM-FR-015:** The system shall support secure password recovery and credential reset procedures.

**PIAM-FR-016:** The system shall support account lockout or equivalent protection against repeated authentication failures.

**PIAM-FR-017:** The system shall support session termination and security-driven session invalidation.

**PIAM-FR-018:** Suspended or deactivated accounts shall not be allowed to establish new authenticated sessions.

**PIAM-FR-019:** Authentication failures and relevant credential-security events shall be auditable.

**PIAM-FR-020:** Privileged operations shall be subject to stronger authentication requirements where defined by security policy.

### 6.3 Platform Roles and Permissions

**PIAM-FR-021:** The system shall support platform-specific roles.

**PIAM-FR-022:** A platform role shall consist of one or more explicit platform permissions.

**PIAM-FR-023:** Permissions shall identify individual capabilities rather than relying only on broad role names.

**PIAM-FR-024:** Platform permissions shall be independent of Tenant Administration and Academy permissions.

**PIAM-FR-025:** The system shall support multiple simultaneous role assignments for a Platform Operator.

**PIAM-FR-026:** A role assignment shall explicitly identify its operator, role, scope, assigner, and lifecycle.

**PIAM-FR-027:** The system shall support effective periods for role assignments.

**PIAM-FR-028:** The system shall support suspension, revocation, and expiration of role assignments.

**PIAM-FR-029:** Removing a role assignment shall not erase its historical record.

**PIAM-FR-030:** Authorization shall be evaluated using the operator's current server-side assignments and applicable policies.

**PIAM-FR-031:** Client-supplied role names, permission identifiers, or scope identifiers shall never independently establish authorization.

### 6.4 Authorization Scopes

**PIAM-FR-032:** Platform IAM shall support authorization scopes appropriate to platform operations.

Initial scope categories shall include:

- Platform.
- Tenant.
- Academy.
- Resource.

**PIAM-FR-033:** A Platform scope assignment shall authorize only the permissions explicitly granted at that scope.

**PIAM-FR-034:** Tenant-scoped assignments shall be limited to the specified Tenant and permitted descendant resources.

**PIAM-FR-035:** Academy-scoped assignments shall be limited to the specified Academy and permitted resources within its boundary.

**PIAM-FR-036:** Resource-scoped assignments shall identify the relevant resource and applicable operation.

**PIAM-FR-037:** A narrower scope shall not automatically grant access outside its boundary.

**PIAM-FR-038:** The system shall deny access when the required scope or resource ownership cannot be established.

**PIAM-FR-039:** Scope evaluation shall account for the current lifecycle state of the target Tenant or Academy.

### 6.5 Role Assignment and Delegation

**PIAM-FR-040:** Only authorized operators shall be able to create or modify Platform Operator role assignments.

**PIAM-FR-041:** The system shall enforce delegation boundaries when an operator assigns roles.

**PIAM-FR-042:** An operator shall not assign permissions or scopes beyond their delegation authority.

**PIAM-FR-043:** The system shall prevent unauthorized privilege escalation through role assignment.

**PIAM-FR-044:** Role assignment changes shall record the acting operator and relevant assignment details.

**PIAM-FR-045:** Sensitive role assignments may require approval from another authorized operator according to security policy.

**PIAM-FR-046:** The system shall support revoking an assignment independently of other assignments belonging to the same operator.

**PIAM-FR-047:** The system shall preserve the history of assignment creation, activation, suspension, expiration, and revocation.

### 6.6 Platform Administration

**PIAM-FR-048:** Platform IAM shall authorize platform administration operations through explicit permissions.

**PIAM-FR-049:** Platform operators may administer Tenant and Academy metadata only when their current permissions and scopes authorize the operation.

**PIAM-FR-050:** Platform permissions shall not automatically grant access to customer academic data.

**PIAM-FR-051:** Platform IAM shall remain independent of the business lifecycle rules owned by Tenancy and Subscription and Billing.

**PIAM-FR-052:** A platform authorization decision shall not independently change the lifecycle state of a Tenant, Academy, or Branch.

**PIAM-FR-053:** Platform administration shall preserve the distinction between operational metadata and customer-owned academic records.

### 6.7 Privileged Customer Data Access

**PIAM-FR-054:** Platform IAM shall not grant general customer academic data access to Platform Operators by default.

**PIAM-FR-055:** Access to customer academic data shall require an explicit Customer Data Access Grant or an equivalent approved authorization mechanism.

**PIAM-FR-056:** A Customer Data Access Grant shall identify:

- The requesting Platform Operator.
- The target Tenant and Academy.
- The permitted data or resource boundary.
- The allowed operations.
- The stated business justification.
- The grantor or approving authority.
- The creation time.
- The expiration time.
- The grant status.

**PIAM-FR-057:** Customer Data Access Grants shall be limited to the minimum access necessary for their stated purpose.

**PIAM-FR-058:** Customer Data Access Grants shall expire automatically at their authorized expiration time.

**PIAM-FR-059:** Authorized security or administrative procedures shall be able to revoke a grant before expiration.

**PIAM-FR-060:** Customer Data Access Grants shall not create Academy IAM accounts or memberships.

**PIAM-FR-061:** Customer Data Access Grants shall not transfer ownership of customer data to Cohesio.

**PIAM-FR-062:** Customer data access shall be auditable at the level supported by the accessed resource and operation.

**PIAM-FR-063:** The system shall distinguish metadata administration from reading or modifying customer academic content.

### 6.8 Emergency Access

**PIAM-FR-064:** The system shall support a controlled emergency access procedure.

**PIAM-FR-065:** Emergency access shall require a documented emergency justification.

**PIAM-FR-066:** Emergency access shall be restricted to the minimum necessary resources and operations.

**PIAM-FR-067:** Emergency access shall be time-limited.

**PIAM-FR-068:** Emergency access shall generate security audit events.

**PIAM-FR-069:** Emergency access activity shall be subject to post-event review.

**PIAM-FR-070:** Emergency access shall not become a permanent role assignment.

**PIAM-FR-071:** Emergency access shall not bypass authentication, logging, or accountability controls.

### 6.9 Audit and Security Events

**PIAM-FR-072:** Platform IAM shall record security-relevant authentication and authorization events.

**PIAM-FR-073:** The system shall record role assignment changes and delegation operations.

**PIAM-FR-074:** The system shall record creation, approval, use, expiration, and revocation of Customer Data Access Grants.

**PIAM-FR-075:** The system shall record emergency access events and subsequent reviews.

**PIAM-FR-076:** Audit records shall identify the acting identity, action, target, timestamp, and outcome where applicable.

**PIAM-FR-077:** Audit records shall be protected against unauthorized modification or deletion.

**PIAM-FR-078:** Ordinary Platform Operators shall not be able to erase or alter audit history.

**PIAM-FR-079:** Audit access shall itself be authorized and auditable.

**PIAM-FR-080:** Security investigations shall be able to correlate relevant events without treating audit records as a source of authorization.

## 7. Core Business Rules

**PIAM-BR-001:** Platform IAM is exclusively responsible for Cohesio platform operator identities.

**PIAM-BR-002:** Platform IAM shall not own customer Tenant administrator accounts.

**PIAM-BR-003:** Platform IAM shall not own Academy user accounts.

**PIAM-BR-004:** Platform role assignments shall never be interpreted as Tenant or Academy role assignments.

**PIAM-BR-005:** A Platform Operator has no implicit access to customer academic records.

**PIAM-BR-006:** Authorization shall be based on explicit permissions and applicable scopes.

**PIAM-BR-007:** A role name alone shall never be sufficient evidence of authorization.

**PIAM-BR-008:** Role assignment delegation shall be constrained by the assigner's authority.

**PIAM-BR-009:** Customer Data Access Grants shall be purpose-bound, scope-bound, and time-bound.

**PIAM-BR-010:** Emergency access shall be exceptional, temporary, and auditable.

**PIAM-BR-011:** Deactivation of a Platform Operator shall not erase historical audit or assignment records.

**PIAM-BR-012:** Platform IAM shall not bypass business invariants enforced by other modules.

**PIAM-BR-013:** Deny-by-default behavior shall apply whenever authorization cannot be established.

**PIAM-BR-014:** Platform IAM authorization shall not depend solely on claims supplied by a client.

**PIAM-BR-015:** Customer data access authorization shall remain separate from ordinary platform administration authorization.

## 8. Initial Platform Permission Categories

The following categories establish a permission taxonomy, not a final list of individual permission identifiers.

| Category | Examples of capabilities |
|---|---|
| Platform Governance | Manage platform-level configuration and administrative policies |
| Operator Management | Create, suspend, deactivate, and manage Platform Operators |
| Role Management | Manage platform roles and permission assignments |
| Tenant Administration | View and administer authorized Tenant metadata |
| Academy Administration | View and administer authorized Academy metadata |
| Domain Management | Manage verified domains and domain reservations |
| Provisioning Operations | Execute authorized provisioning and recovery operations |
| Subscription Administration | View and administer authorized subscription metadata |
| Operational Monitoring | View platform health and operational status |
| Security Operations | Review security events and investigate suspicious activity |
| Audit Administration | Search and review authorized audit records |
| Customer Data Access | Request, approve, or exercise explicitly granted customer-data access |
| Emergency Access | Request, approve, or exercise emergency access |

The exact permissions, role composition, and assignment rules will be defined in the Platform IAM domain and authorization design.

## 9. Non-Functional Requirements

### 9.1 Security

**PIAM-NFR-001:** Platform IAM shall follow least-privilege principles.

**PIAM-NFR-002:** Platform IAM shall enforce separation between the three identity contexts.

**PIAM-NFR-003:** Sensitive operations shall require server-side authorization.

**PIAM-NFR-004:** Authentication credentials and security secrets shall never be exposed in logs or audit records.

**PIAM-NFR-005:** Privileged operations shall use appropriate authentication assurance and session controls.

**PIAM-NFR-006:** Customer data access shall be explicitly authorized and auditable.

**PIAM-NFR-007:** Authorization failures shall fail closed.

### 9.2 Reliability

**PIAM-NFR-008:** Platform IAM shall preserve consistent authorization state.

**PIAM-NFR-009:** Failed security-sensitive operations shall not leave partially applied role assignments or access grants.

**PIAM-NFR-010:** Audit events for security-sensitive actions shall be reliably persisted.

### 9.3 Maintainability

**PIAM-NFR-011:** Platform IAM shall remain independent of Tenant Administration IAM and Academy IAM implementations.

**PIAM-NFR-012:** New platform permissions and roles shall be introduced without changing the identity ownership of other contexts.

**PIAM-NFR-013:** Platform IAM shall integrate with other modules through explicit contracts.

### 9.4 Observability

**PIAM-NFR-014:** Authentication, authorization, and privileged-access activity shall be observable.

**PIAM-NFR-015:** Operational telemetry shall not disclose credentials, secrets, or unnecessary customer content.

### 9.5 Privacy and Retention

**PIAM-NFR-016:** Platform IAM shall collect only personal information necessary for operator identity and administration.

**PIAM-NFR-017:** Account deactivation shall preserve records needed for security and accountability.

**PIAM-NFR-018:** Retention and erasure policies shall be applied consistently with the platform's governance and legal requirements.

## 10. Initial Acceptance Criteria

The initial Platform IAM implementation shall satisfy these outcomes:

1. A Platform Operator can authenticate independently of customer identities.
2. A customer Tenant administrator cannot use Tenant IAM credentials as proof of Platform Operator identity.
3. Platform roles contain explicit permissions.
4. Operators can hold multiple scoped role assignments.
5. An operator cannot assign privileges beyond their delegation authority.
6. A platform-level administrative permission does not automatically grant customer academic data access.
7. A Customer Data Access Grant has a defined purpose, target, operation boundary, and expiration.
8. Expired or revoked grants cannot authorize further access.
9. Emergency access is temporary and auditable.
10. Security-relevant administrative actions produce protected audit records.
11. Deactivating an operator prevents new authenticated access without deleting historical accountability records.
12. Authorization fails closed when the operator, permission, scope, or target cannot be validated.

## 11. Dependencies and Integration Boundaries

| Dependency | Interaction |
|---|---|
| Control Plane | Stores Platform IAM identity and authorization data |
| Tenancy | Provides Tenant and Academy identifiers and lifecycle information |
| Subscription and Billing | Provides commercial subscription information for authorized platform operations |
| Audit Infrastructure | Persists security and administrative audit events |
| Platform Administration | Consumes Platform IAM authorization decisions |
| Support | Requests controlled access for approved support activities |
| Academy modules | Enforce their own data ownership and business rules when customer data access is explicitly granted |

Platform IAM does not own the business data of these modules.

## 12. Assumptions and Open Decisions

The following matters require further design and policy decisions:

- Exact platform operator invitation and onboarding workflow.
- Mandatory MFA policy and permitted authentication methods.
- Session duration and privileged session reauthentication policy.
- Initial predefined platform roles.
- Role approval and separation-of-duties requirements.
- Whether customer-data access requires customer approval, internal approval, or both for different access categories.
- Whether read-only support access and write access require different grant workflows.
- Emergency access approval and post-event review procedures.
- Audit retention and tamper-evidence implementation.
- Break-glass availability when normal approval infrastructure is unavailable.
- Customer notification requirements for support access.
- Exact data-access enforcement mechanism across independently isolated Academy databases.

These decisions must not weaken the core rules of identity separation, least privilege, explicit authorization, and auditability.

## 13. Version History

| Version | Date | Description |
|---|---|---|
| 0.1 | 2026-12-11 | Initial Platform IAM requirements |

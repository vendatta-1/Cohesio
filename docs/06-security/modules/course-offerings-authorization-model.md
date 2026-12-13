# Course Offerings & Delivery — Authorization Model

**Document ID:** COH-SEC-OFFERINGS  
**Version:** 0.1  
**Status:** Initial Authorization Specification  
**Bounded Context:** Course Offerings & Delivery  
**Product:** Cohesio  
**Authorization Model:** Contextual Scoped RBAC

---

## 1. Purpose

This document defines authorization requirements for the Course Offerings & Delivery module.

It establishes:

- Permission definitions.
- Supported authorization scopes.
- Resource ownership requirements.
- Role and delegation boundaries.
- Authorization requirements for each operation.
- Instructor access rules.
- Cross-Academy isolation.
- Application and Presentation enforcement responsibilities.
- Authorization testing requirements.

This model follows the platform-wide IAM and scoped authorization standards.

---

## 2. Authorization Principles

The module follows these principles:

1. Authorization is based on explicit permissions.
2. Permissions are granted through scoped role assignments.
3. Role names alone do not authorize operations.
4. Authorization is evaluated within the correct identity context.
5. Academy and Branch ownership must be verified.
6. Resource-level access must be checked where required.
7. Client-supplied identifiers are never proof of ownership.
8. Cross-Academy access is denied by default.
9. Instructors receive only explicitly assigned operational capabilities.
10. Student identity or enrollment does not automatically grant Offering administration permissions.
11. Permission assignment and delegation remain owned by IAM.
12. Business lifecycle rules remain owned by the Offerings Domain.

Authorization does not replace domain validation.

A user may be authorized to publish an Offering while the Offering is still ineligible for publication. Both authorization and domain validation must succeed.

---

## 3. Authorization Context

The module operates within Academy IAM.

Every authorization decision must identify:

- Actor identity.
- Identity context.
- Academy scope.
- Assigned role.
- Permission.
- Requested resource.
- Resource ownership.
- Relevant Branch scope, when applicable.

The Offerings module does not authenticate users or maintain independent credentials.

Authentication and identity lifecycle belong to Academy IAM.

---

## 4. Authorization Scopes

### 4.1 Academy Scope

Academy scope covers operations within one Academy.

It is appropriate for:

- Academy-wide availability administration.
- Managing Offerings across authorized Branches.
- Academy-level operational oversight.
- Delegated administration across multiple Branches.

An Academy-scoped permission does not automatically bypass an explicit restriction in the assigned role or delegation policy.

### 4.2 Branch Scope

Branch scope limits an operation to one Branch.

It is appropriate for:

- Requesting Course availability.
- Managing Branch Offerings.
- Managing Cohorts.
- Scheduling delivery.
- Assigning instructors.
- Managing Branch-level capacity configuration.

A Branch-scoped assignment must not authorize access to another Branch.

### 4.3 Resource Scope

Resource scope may be used for an individual Offering or Cohort when narrower access is necessary.

Examples:

- An instructor assigned to one Offering.
- An instructor assigned to a specific Cohort.
- A delegated operator responsible for a particular delivery instance.

Resource authorization must verify the resource's ownership chain before granting access.

Resource scope does not replace Academy and Branch ownership checks.

---

## 5. Permission Catalog

Permission identifiers are stable machine-readable identifiers.

Permission descriptions may change without changing their identifiers.

### 5.1 Availability Permissions

| Permission | Purpose | Minimum intended scope |
|---|---|---|
| `offerings.availability.view` | View availability records | Academy / Branch |
| `offerings.availability.request` | Request Course availability | Branch |
| `offerings.availability.approve` | Approve pending availability | Academy |
| `offerings.availability.suspend` | Suspend availability | Academy |
| `offerings.availability.restore` | Restore suspended availability | Academy |
| `offerings.availability.withdraw` | Withdraw availability | Academy |

Approval and automatic approval are separate concepts.

Automatic approval is governed by Academy policy and is executed by the Application workflow. It is not a permission granted to the requester.

### 5.2 Offering Permissions

| Permission | Purpose | Minimum intended scope |
|---|---|---|
| `offerings.offering.view` | View Offering details | Academy / Branch / Resource |
| `offerings.offering.create` | Create an Offering | Branch |
| `offerings.offering.update` | Update editable Offering details | Branch |
| `offerings.offering.schedule` | Configure Offering scheduling | Branch |
| `offerings.offering.publish` | Publish an Offering | Branch |
| `offerings.offering.activate` | Activate an Offering | Branch |
| `offerings.offering.complete` | Complete an Offering | Branch |
| `offerings.offering.cancel` | Cancel an Offering | Branch |

Each lifecycle operation is independently authorized.

Having permission to create an Offering does not imply permission to publish or activate it.

### 5.3 Cohort Permissions

| Permission | Purpose | Minimum intended scope |
|---|---|---|
| `offerings.cohort.view` | View Cohort details | Academy / Branch / Resource |
| `offerings.cohort.create` | Create a Cohort | Branch |
| `offerings.cohort.update` | Update Cohort details | Branch |
| `offerings.cohort.schedule` | Configure Cohort schedules | Branch |
| `offerings.cohort.publish` | Publish a Cohort | Branch |
| `offerings.cohort.activate` | Activate a Cohort | Branch |
| `offerings.cohort.complete` | Complete a Cohort | Branch |
| `offerings.cohort.cancel` | Cancel a Cohort | Branch |

Cohort access must be evaluated through its parent Offering.

### 5.4 Instructor Assignment Permissions

| Permission | Purpose | Minimum intended scope |
|---|---|---|
| `offerings.instructor.view` | View instructor assignments | Academy / Branch / Resource |
| `offerings.instructor.assign` | Assign instructors | Branch |
| `offerings.instructor.remove` | Remove or end instructor assignments | Branch |

Instructor assignment is an Offerings operation.

People remains the authority for Instructor identity and profile eligibility.

### 5.5 Capacity Permissions

| Permission | Purpose | Minimum intended scope |
|---|---|---|
| `offerings.capacity.view` | View capacity configuration | Academy / Branch / Resource |
| `offerings.capacity.manage` | Change capacity configuration | Branch |

Capacity configuration does not grant the ability to enroll learners or allocate seats.

Enrollment remains responsible for actual enrollment and seat allocation.

---

## 6. Operation Authorization Matrix

The following matrix defines the minimum authorization requirements.

| Operation | Required permission | Scope |
|---|---|---|
| View availability | `offerings.availability.view` | Academy / Branch |
| Request availability | `offerings.availability.request` | Branch |
| Approve availability | `offerings.availability.approve` | Academy |
| Suspend availability | `offerings.availability.suspend` | Academy |
| Restore availability | `offerings.availability.restore` | Academy |
| Withdraw availability | `offerings.availability.withdraw` | Academy |
| View Offering | `offerings.offering.view` | Academy / Branch / Resource |
| Create Offering | `offerings.offering.create` | Branch |
| Update Offering | `offerings.offering.update` | Branch |
| Schedule Offering | `offerings.offering.schedule` | Branch |
| Publish Offering | `offerings.offering.publish` | Branch |
| Activate Offering | `offerings.offering.activate` | Branch |
| Complete Offering | `offerings.offering.complete` | Branch |
| Cancel Offering | `offerings.offering.cancel` | Branch |
| View Cohort | `offerings.cohort.view` | Academy / Branch / Resource |
| Create Cohort | `offerings.cohort.create` | Branch |
| Update Cohort | `offerings.cohort.update` | Branch |
| Schedule Cohort | `offerings.cohort.schedule` | Branch |
| Publish Cohort | `offerings.cohort.publish` | Branch |
| Activate Cohort | `offerings.cohort.activate` | Branch |
| Complete Cohort | `offerings.cohort.complete` | Branch |
| Cancel Cohort | `offerings.cohort.cancel` | Branch |
| View instructor assignments | `offerings.instructor.view` | Academy / Branch / Resource |
| Assign instructor | `offerings.instructor.assign` | Branch |
| Remove instructor | `offerings.instructor.remove` | Branch |
| View capacity | `offerings.capacity.view` | Academy / Branch / Resource |
| Manage capacity | `offerings.capacity.manage` | Branch |

The actual authorization decision also considers role assignment validity, delegation, resource ownership, and any additional policy restrictions.

---

## 7. Role Examples

Roles are defined and managed by Academy IAM.

This document provides capability examples, not hard-coded role definitions.

### 7.1 Academy Administrator

An Academy Administrator may receive:

- Academy-wide availability management permissions.
- Offering management permissions across delegated Branches.
- Cohort management permissions across delegated Branches.
- Instructor assignment permissions.
- Capacity management permissions.

The exact permission set remains configurable through Academy IAM.

### 7.2 Branch Manager

A Branch Manager may receive:

- Branch availability request permission.
- Branch Offering management permissions.
- Branch Cohort management permissions.
- Scheduling permissions.
- Instructor assignment permissions.
- Capacity permissions where delegated.

A Branch Manager does not receive availability approval merely because they manage a Branch.

An Academy may explicitly delegate approval authority to a Branch Manager when its governance policy allows it. This must be represented by a valid scoped role assignment and delegation rule.

### 7.3 Instructor

An Instructor may receive:

- Read access to assigned Offerings.
- Read access to assigned Cohorts.
- Schedule visibility.
- Explicit operational permissions required for assigned teaching responsibilities.

An Instructor does not automatically receive:

- Offering creation.
- Offering publication.
- Offering activation.
- Offering cancellation.
- Capacity management.
- Instructor assignment management.
- Access to unrelated Branch Offerings.

Instructor access is derived from valid assignments and explicitly granted permissions.

### 7.4 Student

A Student receives no Offerings administration permissions by default.

Student access to course delivery information is determined by Enrollment, Learning, and other applicable module policies.

Enrollment does not imply Offering administration authority.

### 7.5 Custom Roles

Academy IAM may define custom roles using the permission catalog.

Custom roles must obey:

- Scope restrictions.
- Delegation restrictions.
- Identity context boundaries.
- Resource ownership requirements.
- Platform-level permission assignment controls.

The Offerings module does not create or manage roles.

---

## 8. Branch Availability Authorization

### 8.1 Requesting Availability

A Branch Manager with `offerings.availability.request` may request availability for a Course within the assigned Branch.

The requester must not be allowed to modify the Course's Academy ownership or the target Branch.

### 8.2 Approving Availability

Approval requires:

- `offerings.availability.approve`.
- A valid Academy-scoped assignment, or an explicitly delegated approval scope.
- A valid pending availability record.
- An actor authorized to approve the requested Course and Branch combination.

The system must not assume that the person who requested availability can approve it.

If an Academy explicitly permits self-approval, that policy must be represented and enforced deliberately rather than emerging from broad permissions.

### 8.3 Automatic Approval

Automatic approval is a policy-driven Application workflow.

The system must:

1. Retrieve the current Academy policy.
2. Determine whether approval is mandatory.
3. Create the availability record in the appropriate state.
4. Record the actor and policy context.
5. Publish the appropriate event.

The requester does not receive approval authority through this process.

---

## 9. Offering Authorization

Every Offering belongs to exactly one Academy and one Branch.

Before authorizing an Offering operation, the system must establish:

1. The actor belongs to the relevant Academy IAM context.
2. The actor has the required permission.
3. The role assignment covers the target scope.
4. The Offering belongs to the target Academy.
5. The Offering belongs to the authorized Branch.
6. The requested action is permitted at that scope.

The Application layer must load or resolve the resource ownership chain before completing a resource-level authorization decision.

A client cannot bypass Branch restrictions by changing an Offering ID in a request.

### 9.1 Lifecycle Permissions

The following permissions remain independent:

- Create.
- Update.
- Schedule.
- Publish.
- Activate.
- Complete.
- Cancel.

An implementation must not silently treat these permissions as one broad `manage` permission.

A custom role may contain multiple permissions, but the individual checks remain explicit.

---

## 10. Cohort Authorization

Every Cohort belongs to exactly one Offering.

Its authorization context is resolved through:

```text
Cohort
   |
   v
CourseOffering
   |
   v
Academy + Branch
```

The system must verify the parent Offering before authorizing a Cohort operation.

A Cohort identifier alone does not establish access.

### 10.1 Branch Operators

Branch operators may manage Cohorts when they possess the required permission for the parent Offering's Branch.

### 10.2 Instructors

An Instructor may access a Cohort when:

1. The Instructor identity is valid in the same Academy.
2. A valid applicable instructor assignment exists.
3. The requested operation is permitted for the Instructor's responsibility.
4. The assignment is active and effective at the relevant time.
5. No explicit restriction prevents the requested operation.

Assignment to one Cohort does not imply access to other Cohorts in the same Offering.

Assignment to an Offering does not automatically authorize every administrative operation on that Offering.

---

## 11. Instructor Assignment Authorization

Only actors with `offerings.instructor.assign` may create instructor assignments.

Only actors with `offerings.instructor.remove` may end or remove an assignment.

The workflow must also validate eligibility through People.

The following conditions must hold:

- Instructor belongs to the same Academy.
- Instructor Profile is eligible.
- Assignment dates are valid.
- Assignment does not violate applicable scheduling or assignment constraints.
- Actor is authorized at the Offering's Branch scope.

An instructor cannot assign themselves unless an explicit policy and permission allow it.

An Instructor's existing assignment does not grant authority to assign additional instructors.

---

## 12. Capacity Authorization

Capacity management requires `offerings.capacity.manage`.

Viewing capacity requires `offerings.capacity.view`.

A capacity manager may:

- Set or change an Offering capacity ceiling.
- Configure Cohort capacity.
- View capacity configuration.

A capacity manager may not:

- Enroll learners.
- Allocate seats.
- Override Enrollment ownership.
- Bypass capacity coordination requirements.

The Application layer must verify the Offering and Cohort ownership chain and use the Enrollment contract when capacity changes require enrollment validation.

---

## 13. Resource Ownership and Isolation

### 13.1 Ownership Invariants

The following relationships are mandatory:

- Offering AcademyId must match its Course's Academy.
- Offering AcademyId must match its Branch's Academy.
- Offering CourseVersionId must reference a version of its Course.
- Availability AcademyId must match its Course and Branch ownership.
- Cohort must belong to exactly one Offering.
- Instructor assignment must reference an eligible Instructor in the same Academy.

### 13.2 Cross-Academy Isolation

Cross-Academy access is denied by default.

An actor in Academy A cannot access:

- Academy B availability records.
- Academy B Offerings.
- Academy B Cohorts.
- Academy B instructor assignments.
- Academy B capacity information.

A matching identifier or client-supplied AcademyId cannot override this rule.

### 13.3 Parent-Child Validation

For every resource-level operation, verify the complete ownership chain.

Example:

```text
Actor
  |
  v
Academy IAM Assignment
  |
  v
Academy
  |
  v
Branch
  |
  v
Course Offering
  |
  v
Cohort
```

Authorization must fail closed if ownership cannot be established.

---

## 14. Delegation Rules

Delegation is owned by Academy IAM.

The Offerings module consumes the result of the authorization decision.

Delegation must constrain:

- Which permissions may be assigned.
- Which scopes may be assigned.
- Which Branches may be managed.
- Whether approval authority may be delegated.
- Whether privileged lifecycle operations may be delegated.
- Whether resource-level assignments are allowed.

An actor must not grant permissions exceeding their own delegation authority.

A Branch Manager cannot create an Academy-wide permission assignment merely because they have a Branch-scoped role.

The module must not implement a separate permission delegation system.

---

## 15. Authorization Enforcement Architecture

Authorization is enforced through the shared Application pipeline and resource authorization handlers.

### 15.1 Pipeline Responsibilities

The shared authorization behavior is responsible for:

- Obtaining the authenticated actor context.
- Resolving the required permission.
- Evaluating identity context.
- Evaluating role assignments and scope.
- Applying delegation restrictions.
- Rejecting unauthorized requests before business operations execute.

### 15.2 Resource Authorization

Some operations require loading a resource before the final authorization decision.

Examples:

- Updating an Offering.
- Cancelling a Cohort.
- Removing an Instructor assignment.
- Managing capacity for a specific Offering.

The Application workflow must load the necessary resource and use a resource-aware authorization service before executing the operation.

### 15.3 Domain Responsibilities

Domain aggregates must not depend on:

- ASP.NET Core authorization.
- HttpContext.
- ClaimsPrincipal.
- JWT parsing.
- IAM database repositories.
- HTTP endpoint filters.

Aggregates enforce business invariants, not caller identity.

### 15.4 Presentation Responsibilities

Presentation must:

- Authenticate requests through configured authentication infrastructure.
- Pass the authenticated request context to Application.
- Map unauthorized and forbidden results to the correct HTTP responses.
- Avoid implementing separate business authorization rules.

---

## 16. Audit Requirements

The system must record security-sensitive authorization and administrative operations.

Relevant actions include:

- Availability approval.
- Availability suspension and restoration.
- Offering publication.
- Offering activation.
- Offering cancellation.
- Cohort publication and activation.
- Instructor assignment and removal.
- Capacity changes.
- Denied privileged operations where security auditing policy requires it.

Audit records should identify:

- ActorReference.
- AcademyId.
- BranchId when applicable.
- Resource identity.
- Permission or action.
- Previous and new state where applicable.
- OccurredAtUtc.
- CorrelationId.
- Outcome.

Sensitive credentials, tokens, and unnecessary personal data must never be written to audit records.

Entity audit metadata is not a replacement for security audit records.

---

## 17. Authorization Error Handling

Expected authorization failures must use the shared Result contract when authorization is evaluated inside an Application use case or authorization behavior.

Representative errors:

```text
authorization.unauthenticated
authorization.forbidden
authorization.invalid_context
authorization.scope_mismatch
authorization.resource_not_owned
authorization.delegation_exceeded
```

Authentication middleware handles missing or invalid authentication before Application execution.

Forbidden access must not disclose whether an unrelated Academy resource exists when doing so would reveal sensitive information.

The API layer maps errors according to the shared response and HTTP mapping standards.

---

## 18. Authorization Testing Requirements

### 18.1 Permission Tests

Test that:

- Every protected command requires its declared permission.
- Read operations enforce their declared read permission.
- Lifecycle permissions are independently enforced.
- Capacity permissions do not imply enrollment permissions.
- Instructor assignment permissions do not imply Offering administration.

### 18.2 Scope Tests

Test that:

- Academy-scoped operators can access only their Academy.
- Branch-scoped operators can access only their assigned Branches.
- Resource-scoped instructors can access only assigned resources.
- Branch scope cannot be elevated through client-supplied IDs.
- Academy-level permissions are evaluated according to explicit role and delegation rules.

### 18.3 Ownership Tests

Test that:

- Offering AcademyId matches Course AcademyId.
- Offering AcademyId matches Branch AcademyId.
- Cohort belongs to the expected Offering.
- Instructor belongs to the correct Academy.
- Course Version belongs to the referenced Course.
- Cross-Academy resource access is denied.

### 18.4 Lifecycle Authorization Tests

Test that:

- Requesting availability does not imply approval permission.
- Automatic approval follows Academy policy.
- Publishing requires publication permission.
- Activation requires activation permission.
- Cancellation requires cancellation permission.
- An Instructor cannot cancel an Offering merely because they are assigned to it.

### 18.5 Negative Security Tests

Explicitly test:

1. Academy A cannot access Academy B Offerings.
2. Branch A cannot manage Branch B Offerings.
3. A Branch Manager cannot approve availability without delegated approval authority.
4. An Instructor cannot modify an unrelated Cohort.
5. An Instructor cannot assign themselves without explicit permission.
6. A Student cannot access administrative Offering operations.
7. Changing an identifier in the request does not bypass authorization.
8. A revoked role assignment stops authorizing new operations.
9. An expired assignment does not authorize access.
10. An actor cannot exceed delegated permission or scope.

---

## 19. Implementation Constraints

The implementation must preserve these rules:

- Academy IAM owns roles, permissions, and assignments.
- Offerings owns Offering and Cohort business lifecycle.
- People owns Instructor identity and profile eligibility.
- Catalog owns Course and Course Version lifecycle.
- Enrollment owns learner enrollment and seat allocation.
- Authorization is explicit, scoped, and fail-closed.
- No global role claim is sufficient by itself.
- No client-provided identifier is trusted as ownership proof.
- No cross-Academy access is allowed by default.
- No domain aggregate depends on IAM or ASP.NET Core.
- No module creates a competing authorization model.

---

## 20. Status

**Status:** Initial Authorization Specification

This document establishes the authorization boundaries for Course Offerings & Delivery.

The next architecture documents will define the module's integration contracts, persistence consistency, and testing strategy.

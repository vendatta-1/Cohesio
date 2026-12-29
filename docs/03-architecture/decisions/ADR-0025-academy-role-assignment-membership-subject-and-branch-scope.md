# ADR-0025: Academy Role-Assignment Membership Subject and Branch Scope Authorization

- **Status:** Proposed
- **Date:** 2026-12-29
- **Related ADRs:** ADR-0007, ADR-0020, ADR-0021, ADR-0022, ADR-0023
- **Resolves:** Open conflict noted in [IAM Domain Implementation Baseline §3.3](../../09-engineering/iam-domain-implementation-baseline.md)

## 1. Context

`docs/09-engineering/iam-domain-implementation-baseline.md §3.3` identified an unresolved modeling inconsistency regarding whether an `AcademyRoleAssignment` should reference `AcademyAccountId` or `AcademyMembershipId`, and required explicit resolution before finalizing Academy IAM role assignments and Branch-scoped authorization.

## 2. Problem

In Academy IAM (ADR-0021 & ADR-0022):

- `AcademyAccount` represents authentication identity and credential/lockout lifecycle.
- `AcademyMembership` represents participation in the Academy (`Pending`, `Active`, `Suspended`, `Revoked`).
- An Academy can contain multiple **Branches**, and staff/instructors/coordinators must be grantable permissions strictly within one Branch (or across the whole Academy) without leaking access into sibling Branches.

Binding role assignments directly to `AcademyAccountId` would blur authentication identity with Academy participation and diverge from Tenant IAM (ADR-0020), where `TenantRoleAssignment` is bound to `TenantMembershipId`.

## 3. Decision

### 3.1 `AcademyRoleAssignment` Binds to `AcademyMembershipId`
- `AcademyRoleAssignment` references `AcademyMembershipId` as its subject (mirroring `TenantRoleAssignment` → `TenantMembershipId` and honoring ADR-0022).
- During authorization evaluation (`AcademyAuthorizationService`), access requires **both**:
  1. `AcademyAccount.IsEligibleForAuthentication` (`Status == Active`), and
  2. `AcademyMembership.IsEligibleForAuthorization` (`Status == Active`).
- Suspending or revoking an `AcademyMembership` immediately invalidates all role assignments bound to that membership without altering the underlying `AcademyAccount`.

### 3.2 Explicit Context-Specific Academy Scopes (`Academy`, `Branch`, `Resource`)
`AcademyAuthorizationScope` supports exactly three Academy-owned scope types:

- **`Academy`:** Applies across the entire Academy.
- **`Branch`:** Applies strictly to a single non-empty `BranchId`.
- **`Resource`:** Applies to a specific `(ResourceType, ResourceId)` optionally narrowed to a `BranchId`.

### 3.3 Branch Ownership Validation & Branch Isolation
- Assigning a Branch-scoped role or creating a Branch-scoped delegation validates that the target `BranchId` belongs to the current `AcademyId` via the `IAcademyBranchValidator` integration port (implemented against the Tenancy module).
- A role assigned at `Branch A` **never** authorizes operations targeting `Branch B` or the whole `Academy`.
- When evaluating a permission against a `Branch` target, `AcademyAuthorizationService` enforces Branch isolation and supports explicit Academy-wide inheritance (`allowAcademyWideInheritance`, enabled by default for Academy-level administrators while keeping Branch-only roles strictly confined).

## 4. Alternatives Considered

1. **Bind `AcademyRoleAssignment` to `AcademyAccountId`:** Rejected — conflates authentication lifecycle with membership participation and breaks symmetry with Tenant IAM.
2. **Global `ScopeType` enum shared across Platform, Tenant, and Academy:** Rejected — violates ADR-0023 and mixes incompatible hierarchy levels (`Platform` vs `Tenant` vs `Branch`).

## 5. Consequences

### Positive
- Clean separation between authentication (`AcademyAccount`) and authorization participation (`AcademyMembership`).
- Enforces strict Branch-level isolation and authoritative Tenancy Branch ownership validation.
- Reconciles the open item in `iam-domain-implementation-baseline.md §3.3`.

### Trade-offs
- Every Academy IAM host composition must provide an `IAcademyBranchValidator` adapter backed by Tenancy metadata before creating Branch-scoped role assignments or delegations.

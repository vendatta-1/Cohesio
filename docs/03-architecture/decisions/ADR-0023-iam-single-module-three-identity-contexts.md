# ADR-0023: Single IAM Module with Three Independent Identity Contexts

- **Status:** Proposed
- **Date:** 2026-12-27
- **Related ADRs:** ADR-0003, ADR-0017, ADR-0019, ADR-0020, ADR-0021, ADR-0022

## 1. Context

Cohesio requires three distinct identity and access-management contexts:

- Platform IAM
- Tenant IAM
- Academy IAM

Each context has its own identity population, authentication boundary, authorization rules, and persistence requirements.

Maintaining three separate physical IAM modules would introduce unnecessary project and dependency complexity.

The implementation needs one physical IAM module while preserving the logical and operational boundaries between these contexts.

## 2. Decision

IAM will be implemented as one physical module containing three logically independent identity contexts.

The production project structure is:

    src/
    └── IAM/
        ├── Cohesio.IAM.Domain/
        ├── Cohesio.IAM.Application/
        ├── Cohesio.IAM.Infrastructure/
        └── Cohesio.IAM.Presentation/

The contexts will be organized inside each project where applicable.

For example:

    Cohesio.IAM.Domain/
    ├── Platform/
    ├── Tenant/
    └── Academy/

The same logical separation applies to Application, Infrastructure, and Presentation.

## 3. Identity Contexts

### 3.1 Platform IAM

Platform IAM manages identities that operate the Cohesio platform itself.

Responsibilities:

- Platform operators
- Platform roles and permissions
- Platform role assignments
- Platform delegations
- Platform-specific security policies

Platform IAM belongs to the Control Plane.

### 3.2 Tenant IAM

Tenant IAM manages identities that administer and operate a tenant.

Responsibilities:

- Tenant accounts
- Tenant memberships
- Tenant roles and permissions
- Tenant role assignments
- Tenant invitations
- Tenant delegations
- Tenant security policies
- Academy provisioning administration

Tenant IAM belongs to the Control Plane.

### 3.3 Academy IAM

Academy IAM manages identities that access an individual academy.

Responsibilities:

- Academy accounts
- Academy memberships
- Academy roles and permissions
- Academy role assignments
- Academy invitations
- Academy delegations
- Academy security policies

Academy IAM belongs to the Academy data plane.

## 4. Context Isolation

A single physical module does not mean a shared identity model.

The following boundaries must remain independent:

1. Platform, Tenant, and Academy identities must not become one generic account entity.
2. Each context owns its role and permission definitions.
3. Each context owns its role-assignment rules.
4. Each context owns its authorization scopes.
5. Each context has its own authentication and identity lifecycle requirements.
6. Each context preserves its designated persistence boundary.
7. Cross-context communication uses explicit contracts.

Do not introduce generic business entities merely because two contexts have similarly named concepts.

Shared technical abstractions may be used only when they represent genuinely common technical behavior without merging business rules.

## 5. Persistence Boundaries

Physical project organization does not dictate database sharing.

- Platform IAM data belongs to the Control Plane persistence boundary.
- Tenant IAM data belongs to the Control Plane persistence boundary.
- Academy IAM data belongs to the corresponding Academy persistence boundary.

Infrastructure must preserve these boundaries through separate persistence configurations and appropriate database contexts.

The exact database and schema arrangement remains governed by the data architecture decisions.

## 6. Project Responsibilities

| Project | Responsibility |
|---|---|
| Domain | Identity and authorization business rules, entities, value objects, and domain events |
| Application | Use cases, commands, queries, validation, and application contracts |
| Infrastructure | Persistence and external technical integrations |
| Presentation | HTTP endpoints and request/response contracts |

A context must not bypass another context's Application contracts to access its internal implementation.

## 7. Testing Structure

The IAM module initially uses five test projects:

    tests/
    └── IAM/
        ├── Cohesio.IAM.Domain.Tests/
        ├── Cohesio.IAM.Application.Tests/
        ├── Cohesio.IAM.Infrastructure.Tests/
        ├── Cohesio.IAM.Presentation.Tests/
        └── Cohesio.IAM.Architecture.Tests/

Tests should be organized by context within the relevant test project.

Additional test projects require a concrete justification.

## 8. Consequences

### Positive

- One physical IAM module and one production project set.
- Clear logical separation between the three identity contexts.
- Reduced project and dependency-management overhead.
- Independent identity and authorization rules.
- Explicit persistence boundaries.

### Trade-offs

- Project-level separation does not automatically enforce every context boundary.
- Architecture tests and code reviews must protect context isolation.
- Developers must avoid introducing generic entities that merge context-specific behavior.

## 9. Implementation Constraints

- Do not create separate Platform IAM, Tenant IAM, and Academy IAM project sets.
- Do not merge their accounts, memberships, roles, permissions, or assignments.
- Do not introduce a global authorization scope enum.
- Do not introduce speculative abstractions.
- Reuse BuildingBlocks only for shared technical behavior.
- Keep context-specific business rules inside their respective contexts.

## 10. Documentation Impact

This decision must be reflected in:

- IAM module boundaries
- Architecture overview
- Shared BuildingBlocks architecture
- Platform IAM architecture
- Tenant IAM architecture
- Academy IAM architecture
- IAM implementation plans
- IAM testing strategies

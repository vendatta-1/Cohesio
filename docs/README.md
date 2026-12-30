# Cohesio Documentation

Welcome to the engineering documentation for Cohesio.

This documentation is the authoritative reference for understanding, designing, developing, testing, operating, maintaining, and extending the Cohesio platform.

It documents product requirements, architectural decisions, domain models, module responsibilities, engineering standards, and implementation details.

## Documentation Structure

Cohesio documentation is organized into platform-wide documentation and module-specific documentation.

### Platform-wide Documentation

| Directory | Purpose |
|---|---|
| `00-governance` | Documentation standards, structure, ownership, and governance. |
| `01-product` | Product vision, scope, capabilities, and glossary. |
| `02-requirements` | Master SRS and module-specific requirements. |
| `03-architecture` | System architecture, module boundaries, standards, and ADRs. |
| `04-application` | Application workflows and use-case documentation. |
| `05-domain` | Domain models, entities, relationships, lifecycles, and business rules. |
| `06-security` | Authentication, authorization, identity, and security models. |
| `07-api` | Module API contracts and API conventions. |
| `08-data` | Module data models and persistence documentation. |
| `09-engineering` | Implementation plans, coding practices, and shared Building Blocks. |
| `10-testing` | Testing strategies and quality standards. |
| `11-learning` | Technical explanations, engineering lessons, and implementation notes. |
| `12-operations` | Development environment, deployment, monitoring, and CI/CD. |
| `13-references` | External documentation, books, official resources, and technical references. |

### Requirements Structure

Module requirements are stored under:

`02-requirements/modules/`

Each module's SRS directory contains its current specification, version history, and changelog where applicable.

### Domain Documentation

| Directory | Purpose |
|---|---|
| `05-domain/entities` | Entity and database references. |
| `05-domain/relationships` | Domain entity relationships and cardinalities. |
| `05-domain/business-rules` | Domain invariants and business rules. |
| `05-domain` | Module domain models and lifecycle documentation. |

### Security Documentation

Security documentation is stored under `06-security/`.

- Platform-wide security standards belong in `technical-baseline/`.
- Module authorization models belong in `modules/`.
- Module authorization catalogs and security models remain at the security directory level unless a dedicated module structure is established.

### Engineering & Implemented Reference Documentation

Versioned implementation references, implemented database schemas, application use-case catalogs, operations runbooks, and changelogs:

- `03-architecture/cohesio-system-business-logic-and-integration-guide.md` — [Complete System Business Logic, Module Relationships & Frontend Integration Handbook](03-architecture/cohesio-system-business-logic-and-integration-guide.md) (end-to-end architecture, cross-module contracts, Mermaid sequence flows, React SPA auth/cookie/idempotency playbook, and numeric enum reference).
- `04-application/iam-application-workflows.md` — [Implemented IAM Application Use Cases & Prioritized Backlog](04-application/iam-application-workflows.md) (116 Commands & Queries + 3 Authorization Evaluators).
- `04-application/modules-application-workflows.md` — [Implemented Business Modules Application Use Cases](04-application/modules-application-workflows.md) (51 CQRS Commands & Queries across `Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, `Learning`).
- `07-api/postman/` — Ready-to-import [Postman Collection v2.1 (65 requests across 8 folders)](07-api/postman/Cohesio.postman_collection.json) and [Local Development Environment (43 pre-wired variables)](07-api/postman/Cohesio.Local.postman_environment.json).
- `08-data/iam-implemented-database-schema.md` — [Implemented IAM PostgreSQL Schema & ER Diagrams](08-data/iam-implemented-database-schema.md) (41 tables across `platform_iam`, `tenant_iam`, `academy_iam`).
- `08-data/modules-implemented-database-schema.md` — [Implemented Business Modules PostgreSQL Schema & ER Diagrams](08-data/modules-implemented-database-schema.md) (46 tables across `tenancy`, `billing`, `people`, `catalog`, `offerings`, `learning`).
- `09-engineering/building-blocks/` — Shared BuildingBlocks implementation reference and [changelog](09-engineering/building-blocks/changelog.md) (`v1.5`).
- `09-engineering/iam/` — Versioned IAM implementation reference (`current/`, `versions/`, and [changelog](09-engineering/iam/changelog.md), `v1.5`).
- `09-engineering/modules/` — Versioned Business Modules implementation reference (`current/{tenancy,billing,people,catalog,offerings,learning}.md`, `versions/`, and [changelog](09-engineering/modules/changelog.md), `v2.0`).
- `12-operations/local-development-guide.md` — [Local Development, Docker Compose (Postgres 18 / Redis 7.4 / Seq / Mailpit), Migrations & Scalar Guide](12-operations/local-development-guide.md) (`v1.4`).

### Module Coverage

The current documentation covers:

- Platform IAM
- Tenancy
- Tenant IAM
- Academy IAM
- Subscription & Billing
- People
- Catalog & Curriculum
- Course Offerings
- Learning & Enrollment

Module-specific documentation is organized by document type across the requirements, architecture, domain, security, API, data, engineering, and testing directories.

## Document Authority and Responsibilities

| Document | Responsibility |
|---|---|
| Product Vision | Explains why the product exists and what it aims to achieve. |
| Master SRS | Defines platform-wide functional and non-functional requirements. |
| Module SRS | Defines the requirements and expected behavior of a module. |
| Architecture Documentation | Defines technical structure, boundaries, dependencies, and communication. |
| ADRs | Record significant architectural decisions and their reasoning. |
| Domain Documentation | Defines business concepts, entities, relationships, invariants, and rules. |
| Security Documentation | Defines identity, authentication, authorization, and security requirements. |
| API Contracts | Define externally exposed module interfaces. |
| Data Documentation | Defines persistence models and database structures. |
| Engineering Documentation | Defines implementation standards and practices. |
| Testing Documentation | Defines how correctness, reliability, and quality are verified. |
| Operations Documentation | Defines how the platform is configured, deployed, monitored, and operated. |

## Important Engineering Terms

| Term | Meaning |
|---|---|
| ADR | Architecture Decision Record. |
| SRS | Software Requirements Specification. |
| API | Application Programming Interface. |
| DDD | Domain-Driven Design. |
| CQRS | Command Query Responsibility Segregation. |
| IAM | Identity and Access Management. |
| SaaS | Software as a Service. |
| LMS | Learning Management System. |
| CI/CD | Continuous Integration and Continuous Delivery/Deployment. |
| EF Core | Entity Framework Core. |
| DTO | Data Transfer Object. |
| UoW | Unit of Work. |
| MFA | Multi-Factor Authentication. |
| JWT | JSON Web Token. |
| ORM | Object-Relational Mapper. |

### Cohesio Architectural Terms

| Term | Meaning in Cohesio |
|---|---|
| Modular Monolith | One deployed application organized internally into modules with explicit boundaries. |
| Clean Architecture | Architecture that keeps business and application logic independent of infrastructure details. |
| Vertical Slice Architecture | Organizes functionality around individual use cases or features. |
| Building Blocks | Shared technical components and abstractions used by multiple modules. |
| Control Plane | Central platform responsible for platform-level management, tenancy metadata, subscriptions, and provisioning. |
| Tenant | A customer organization using Cohesio. |
| Academy | An independently managed educational environment belonging to a Tenant. |
| Branch | An organizational subdivision of an Academy. |
| Aggregate | A domain boundary that protects business invariants. |
| Domain Event | An event representing something meaningful that happened within a domain model. |
| Integration Event | A message representing a committed business event communicated across boundaries. |
| Inbox | A mechanism for tracking received messages and preventing duplicate processing. |
| Outbox | A mechanism for storing outgoing messages in the same transaction as the business changes that produced them. |
| Idempotency | The ability to process repeated requests safely without repeating the same logical operation. |

## Documentation Governance

All documentation must follow:

[Documentation Governance](00-governance/documentation-governance.md)

Significant architectural decisions must be recorded in `03-architecture/decisions/`.

Module-specific requirements, architecture, and implementation details must remain consistent with approved platform-wide standards.

## Important Rules

1. The Master SRS defines approved platform requirements.
2. Module SRS documents define individual module requirements.
3. Architecture documentation defines technical structure and boundaries.
4. ADRs record significant engineering decisions and their reasoning.
5. Domain documentation defines business concepts and invariants.
6. Engineering documentation defines implementation standards.
7. Module documentation must remain consistent with approved platform-wide standards.
8. Implementation must not silently contradict approved requirements or architectural decisions.
9. When an approved decision changes, update its documentation and record the change appropriately.
10. Avoid duplicating shared documentation. Reference the authoritative document instead.

## Documentation Maintenance

When implementing or changing a feature:

- Update the relevant module documentation.
- Update shared documentation if a platform-wide rule or convention changes.
- Record significant architectural decisions.
- Keep examples and implementation instructions consistent with the actual codebase.
- Remove or update obsolete documentation when its content is no longer valid.

---

**Cohesio Documentation**  
The authoritative engineering reference for the Cohesio platform.

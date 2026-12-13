# 11 — Learning and Engineering Knowledge

## Purpose

This folder is the engineering knowledge library for Cohesio.

It explains technical concepts, architectural patterns, and implementation choices used by the project. It is not the source of truth for business requirements or domain rules.

## Suggested structure

```text
11-learning/
├── architecture/
├── dotnet/
├── database/
├── security/
├── messaging/
├── testing/
├── patterns/
└── README.md
```

## What belongs here?

Examples:
- Why Cohesio uses a modular monolith initially.
- Clean Architecture dependency direction.
- Aggregate roots and consistency boundaries.
- CQRS and vertical slices.
- Domain Events versus Integration Events.
- Outbox, Inbox, and idempotency.
- PostgreSQL indexes and concurrency.
- EF Core mapping and migrations.
- OAuth2/OIDC and scoped authorization.
- Testing strategies and Testcontainers.

## What does not belong here?

- Module-specific business requirements: `docs/02-requirements/`.
- Domain entity definitions: `docs/05-domain/entity/`.
- Domain relationships: `docs/05-domain/relationships/`.
- Business rules: `docs/05-domain/business-rules/`.
- Operational deployment procedures: `docs/12-operations/`.

## Documentation rule

Learning material must explain why a technique is used, when it is appropriate, its trade-offs, and how Cohesio applies it. Avoid copying external tutorials without connecting them to project decisions.

# Cohesio IAM Implementation Documentation

**Document ID:** COH-ENG-IAM-README  
**Current Version:** 1.5  
**Status:** Under Review  
**Date:** 2026-12-30  
**Module:** IAM (`src/IAM/Cohesio.IAM.*`)  
**Related ADRs:** ADR-0001, ADR-0003, ADR-0017, ADR-0019, ADR-0020, ADR-0021, ADR-0022, ADR-0023, ADR-0024, ADR-0025

---

## 1. Purpose

This directory is the authoritative, versioned engineering reference for the **Cohesio IAM module** implementation across all four Clean Architecture layers (`Domain`, `Application`, `Infrastructure`, `Presentation`) and all three isolated identity contexts (**Platform IAM**, **Tenant IAM**, and **Academy IAM** including **Branch** scope).

It follows [Documentation Governance](../../00-governance/documentation-governance.md) so every future feature addition, business rule modification, security change, or removal is explicitly recorded with **what changed, why it changed, and how it was implemented**.

---

## 2. Directory Structure

```text
docs/09-engineering/iam/
├── README.md                          # Index, navigation, and versioning rules
├── changelog.md                       # Chronological change history (What / Why / How / Verification)
├── current/
│   ├── iam-implementation-guide.md    # Authoritative current implementation reference
│   └── iam-authentication-and-api.md  # Authentication flows, JWT isolation, MFA, and full endpoint catalog
└── versions/
    ├── v1.0.md                        # Immutable published snapshot of IAM v1.0
    ├── v1.1.md                        # Immutable published snapshot of IAM v1.1 (Auth Security Hardening)
    ├── v1.2.md                        # Immutable published snapshot of IAM v1.2 (API Host, Scalar, Docker Postgres/Redis, Migrations)
    ├── v1.3.md                        # Immutable published snapshot of IAM v1.3 (Serilog/Seq/File, Implemented DB ER & Use Cases)
    ├── v1.4.md                        # Immutable published snapshot of IAM v1.4 (Token Hardening, Permission Policies & Day-0 Bootstrap)
    └── v1.5.md                        # Immutable published snapshot of IAM v1.5 (Outbox/Inbox/Idempotency, SMTP/Mailpit & Pass 2 OAuth)
```

---

## 3. Versioning & Change-Tracking Rules

1. **Always update `current/` alongside code changes.** Code is not complete until the corresponding section in `current/` reflects the new behavior.
2. **Record every behavioral, schema, contract, or security change in [`changelog.md`](changelog.md).** Each entry must include:
   - **Version & Date** (`vMajor.Minor.Patch — YYYY-MM-DD`)
   - **Category** (`Added`, `Changed`, `Fixed`, `Removed`, `Security`)
   - **Why** (requirement, bug, ADR, or security driver)
   - **How** (concrete layers, aggregates, endpoints, tables, or policies touched)
   - **Verification** (test suites executed and counts)
3. **Preserve immutable snapshots under `versions/`.** When a milestone version is completed or approved, freeze a snapshot (`versions/vX.Y.md`) and never silently edit published snapshots.
4. **Record architectural shifts as ADRs** under `docs/03-architecture/decisions/` before altering cross-context boundaries, persistence isolation, or security invariants.

---

## 4. Quick Navigation

- **Current Implementation Guide:** [iam-implementation-guide.md](current/iam-implementation-guide.md)
- **Authentication & HTTP Endpoint Catalog:** [iam-authentication-and-api.md](current/iam-authentication-and-api.md)
- **Implemented Use Cases & Backlog (116 Commands/Queries):** [04-application/iam-application-workflows.md](../../04-application/iam-application-workflows.md)
- **Implemented PostgreSQL Schema & ER Diagrams:** [08-data/iam-implemented-database-schema.md](../../08-data/iam-implemented-database-schema.md)
- **IAM Change History:** [changelog.md](changelog.md)
- **Frozen Snapshots:** [versions/v1.5.md](versions/v1.5.md) (latest) · [versions/v1.4.md](versions/v1.4.md) · [versions/v1.3.md](versions/v1.3.md) · [versions/v1.2.md](versions/v1.2.md) · [versions/v1.1.md](versions/v1.1.md) · [versions/v1.0.md](versions/v1.0.md)
- **Local Development, Docker & Seq Guide:** [12-operations/local-development-guide.md](../../12-operations/local-development-guide.md)
- **BuildingBlocks Change History:** [building-blocks/changelog.md](../building-blocks/changelog.md)
- **Domain Implementation Baseline:** [iam-domain-implementation-baseline.md](../iam-domain-implementation-baseline.md)
- **Architectural Decisions:**
  - [ADR-0023: Single IAM Module with Three Independent Identity Contexts](../../03-architecture/decisions/ADR-0023-iam-single-module-three-identity-contexts.md)
  - [ADR-0024: Isolated ASP.NET Core Identity Stores and Context-Bound JWT Authentication](../../03-architecture/decisions/ADR-0024-iam-isolated-identity-and-jwt-authentication.md)
  - [ADR-0025: Academy Role-Assignment Membership Subject and Branch Scope Authorization](../../03-architecture/decisions/ADR-0025-academy-role-assignment-membership-subject-and-branch-scope.md)

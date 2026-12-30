# Cohesio Business Modules — Implementation & React Integration Guide

**Document ID:** COH-ENG-MODULES-README  
**Current Version:** 2.0  
**Status:** Verified  
**Date:** 2026-12-30  
**Modules Covered:** `Tenancy`, `Billing`, `People`, `Catalog`, `Offerings`, `Learning`

---

## 1. Directory Structure

```text
docs/09-engineering/modules/
├── README.md                  # Index, architecture summary & React quick-start
├── changelog.md               # Chronological change history (What / Why / How / Verification)
├── current/
│   ├── tenancy.md             # Tenancy models, architecture, 10 use cases & tests
│   ├── billing.md             # Billing models, architecture, 7 use cases & tests
│   ├── people.md              # People models, architecture, 7 use cases & tests
│   ├── catalog.md             # Catalog & Curriculum models, architecture, 11 use cases & tests
│   ├── offerings.md           # Course Offerings models, architecture, 10 use cases & tests
│   └── learning.md            # Learning & Enrollment models, architecture, 6 use cases & tests
└── versions/
    ├── v1.0.md                # Superseded initial prototype snapshot
    └── v2.0.md                # Verified 24-project Clean Architecture + 30 test projects snapshot
```

---

## 2. Standalone 4-Layer Architecture Overview

Every business module strictly mirrors `Cohesio.IAM.*` with **four standalone Clean Architecture projects** (`Domain`, `Application`, `Infrastructure`, `Presentation`) and **five dedicated test projects** (`Domain.Tests`, `Application.Tests`, `Infrastructure.Tests`, `Presentation.Tests`, `Architecture.Tests`).

| Module | Guide | Plane / Schema | Use Cases | Migration | Test Suite (`tests/<Module>/`) |
|---|---|---|---|---|---|
| **Tenancy** | [current/tenancy.md](current/tenancy.md) | Control Plane (`tenancy`) | 10 | `20261230112238_InitialTenancy` | 5 projects (`Cohesio.Tenancy.*.Tests`) |
| **Billing** | [current/billing.md](current/billing.md) | Control Plane (`billing`) | 7 | `20261230112258_InitialBilling` | 5 projects (`Cohesio.Billing.*.Tests`) |
| **People** | [current/people.md](current/people.md) | Academy DB (`people`) | 7 | `20261230112316_InitialPeople` | 5 projects (`Cohesio.People.*.Tests`) |
| **Catalog** | [current/catalog.md](current/catalog.md) | Academy DB (`catalog`) | 11 | `20261230112331_InitialCatalog` | 5 projects (`Cohesio.Catalog.*.Tests`) |
| **Offerings** | [current/offerings.md](current/offerings.md) | Academy DB (`offerings`) | 10 | `20261230112347_InitialOfferings` | 5 projects (`Cohesio.Offerings.*.Tests`) |
| **Learning** | [current/learning.md](current/learning.md) | Academy DB (`learning`) | 6 | `20261230112401_InitialLearning` | 5 projects (`Cohesio.Learning.*.Tests`) |

### Cross-Cutting References
- **Implemented PostgreSQL Schemas & ER Diagrams (46 tables across 6 schemas):** [08-data/modules-implemented-database-schema.md](../../08-data/modules-implemented-database-schema.md)
- **Complete Application Use Cases Catalog (51 CQRS Commands & Queries):** [04-application/modules-application-workflows.md](../../04-application/modules-application-workflows.md)
- **Versioned Change History:** [changelog.md](changelog.md)
- **Frozen Snapshots:** [versions/v2.0.md](versions/v2.0.md) (latest) · [versions/v1.0.md](versions/v1.0.md)
- **Cross-Module E2E Integration Tests:** `tests/Modules/Cohesio.Modules.Tests/`

---

## 3. React Frontend Integration Quick-Start

1. **CORS is pre-configured** for `http://localhost:5173` (Vite) and `http://localhost:3000` (Next/CRA) with `credentials: 'include'` and exposed headers `X-Correlation-Id`, `X-Request-Id`, and `Idempotency-Replayed` (`Cohesio:Cors:AllowedOrigins`).
2. **XSS-Safe Auth Flow in React:**
   - Call `POST /api/v1/academy/iam/academies/{academyId}/auth/login` with header `X-Auth-Transport: cookie` and `credentials: 'include'`.
   - Keep `tokens.accessToken` **in React memory** (never `localStorage`); the refresh token is stored automatically in an `HttpOnly; SameSite=Strict` cookie.
   - On `401`, call `POST .../auth/refresh` with `credentials: 'include'` to silently rotate the access token.
3. **Day-1 Seeded IDs (Development):**
   - `TenantId`: `11111111-1111-1111-1111-111111111111`
   - `AcademyId`: `22222222-2222-2222-2222-222222222222` (hostname `demo.cohesio.local`)
   - `BranchId`: `33333333-3333-3333-3333-333333333333` (`Main Campus`)
   - `CourseId`: `44444444-4444-4444-4444-444444444444` (`Full-Stack TypeScript & React`, slug `react-101`, published with 2 sections & 3 lessons)
   - `OfferingId`: `55555555-5555-5555-5555-555555555555`
   - `CohortId`: `66666666-6666-6666-6666-666666666666` (`Cohort A (Evening)`, open for immediate student enrollment)

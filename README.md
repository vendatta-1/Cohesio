# Cohesio — Connected Learning Ecosystems

Cohesio is a **multi-tenant, white-label SaaS Learning Management System (LMS)** built as a **.NET 10 Modular Monolith** with **Clean Architecture**, **Domain-Driven Design (DDD)**, **PostgreSQL**, **Redis**, **Serilog + Seq**, **Outbox-backed Transactional Email**, and a **React + Vite + Redux Toolkit + Bootstrap 5** governance console.

---

## Architecture Overview

Cohesio is organized into **7 standalone 4-layer Clean Architecture modules** (`Domain`, `Application`, `Infrastructure`, `Presentation`) plus shared `BuildingBlocks`, a unified API host (`Cohesio.Api`), and a React management console (`frontend/`):

| Plane | Modules | Purpose |
| :--- | :--- | :--- |
| **Control Plane** (`cohesio_control_plane` DB) | **IAM** (`Platform` + `Tenant`), **Tenancy**, **Billing** | Platform Operators, Customer Tenants, Academies, Branches, Domains, Database Registrations, Commercial Plans, Subscriptions, Quotas & Invoices. |
| **Academy Data Plane** (Per-Academy DB, default `cohesio_academy_dev`) | **IAM** (`Academy`), **People**, **Catalog**, **Offerings**, **Learning** | Academy-local accounts/roles/branches, Persons & Instructor Profiles, Courses/Versions/Curriculum, Branch Offerings/Cohorts/Sessions, Enrollments & Lesson Progress. |

### Key Security & Reliability Features
- **Three Strictly Isolated Identity Planes:** Platform IAM, Tenant IAM, and Academy IAM use separate Identity stores, schemas, and context-bound JWT signing keys.
- **XSS-Safe Auth & Instant Revocation:** Short-lived HS256 access JWTs kept strictly in memory + rotating refresh tokens via `HttpOnly; SameSite=Strict` cookies (`X-Auth-Transport: cookie`), refresh-token replay family revocation, and instant Redis JWT `sid` revocation on logout, suspension, or password reset.
- **Mandatory Email Confirmation & TOTP 2FA:** Outbox-backed welcome & verification emails (`EmailNotVerified` until confirmed), TOTP MFA enrollment (`AAL2`) with single-use recovery codes, and server-side Google OIDC / GitHub OAuth 2.0 + PKCE.
- **Fail-Closed RBAC & Quotas:** Live server-side permission evaluation (`IamPermissionAuthorizationHandler`), time-bounded delegations, and commercial plan limits (`MaxAcademies`, `MaxBranchesPerAcademy`, `MaxUsers`) enforced across Tenancy and IAM.
- **Transactional Outbox, Inbox & HTTP Idempotency:** Atomic Outbox email workers and `Idempotency-Key` protection on retryable creation endpoints.

---

## Repository Structure

```text
Cohesio/
├── src/
│   ├── BuildingBlocks/      # Shared Domain, Application (CQRS/Behaviors), Infrastructure (Outbox/Redis/SMTP), Presentation
│   ├── IAM/                 # Platform, Tenant & Academy Authentication, RBAC, MFA, Sessions, Delegations
│   ├── Tenancy/             # Customer Tenants, Academies, Branches, Domains & DB Registrations
│   ├── Billing/             # Commercial Plans, PlanVersions, Subscriptions, Live Quota Usage, Invoices & Payments
│   ├── People/              # Persons, Learner/Instructor/Staff Profiles
│   ├── Catalog/             # Categories, Courses, Versions, Sections, Lessons, Content Blocks
│   ├── Offerings/           # Branch Course Availability, Offerings, Cohorts, Scheduled Sessions
│   ├── Learning/            # Enrollments & Lesson Progress Tracking
│   └── API/Cohesio.Api/     # Composition Root, Health Checks, Scalar OpenAPI, Dev Auto-Migrator & Seeders
├── frontend/                # React 19 + Vite + Redux Toolkit + Axios + Bootstrap 5 Console (IAM, Tenancy, Billing)
├── tests/                   # 41 xUnit test projects (Domain, Application, Infrastructure, Presentation, Architecture, Modules)
├── docker/                  # PostgreSQL multi-database initialization scripts
├── docs/                    # Architecture, ADRs, DB ER Schemas, Changelogs & Postman Collection v2.1
├── docker-compose.yml       # PostgreSQL 18, Redis 7.4, Seq, Mailpit & Cohesio API
└── Cohesio.slnx             # .NET 10 Solution
```

---

## Prerequisites

- **Docker & Docker Compose** (PostgreSQL 18, Redis 7.4, Seq, Mailpit, and containerized API)
- **.NET 10 SDK** (for running tests or running `Cohesio.Api` directly outside Docker)
- **Node.js 20+ / npm 10+** (for running the React frontend)

---

## Quick Start — Running Locally

### 1. Configure Local Environment Variables
Copy the sample environment file:

```bash
cp .env.example .env
```

> **Port conflict tip:** If you already have a local PostgreSQL service running on port `5432`, either stop it or set `POSTGRES_PORT=5433` in `.env` (and update `appsettings.Development.json` if running the API outside Docker).

### 2. Start Backend & Infrastructure

**Option A — Full Docker Stack (Recommended for first run):**
Starts PostgreSQL, Redis, Seq, Mailpit, and builds/runs `Cohesio.Api` (which automatically applies all EF Core migrations and seeds Day-0 dev accounts and demo LMS data):

```bash
docker compose --profile full up -d --build
```

*(To rebuild only the API after making C# code changes: `docker compose up -d --build api`)*

**Option B — Docker Infrastructure + Local `dotnet run` (Fastest for C# debugging):**

```bash
# Start Postgres, Redis, Seq, and Mailpit only
docker compose up -d postgres redis seq mailpit

# Run the API natively with hot rebuild/debugging
dotnet run --project src/API/Cohesio.Api/Cohesio.Api.csproj
```

### 3. Start the React Console

```bash
cd frontend
npm install
npm run dev
```

Open **`http://localhost:5173`** in your browser.

---

## Local Service URLs

| Service | Local URL | Purpose |
| :--- | :--- | :--- |
| **React Console** | `http://localhost:5173` | IAM, Tenancy (Tenants, Academies & Branches), Billing & Quotas, MFA & Sessions UI |
| **Cohesio API** | `http://localhost:5080` | REST Minimal API host |
| **Scalar API Reference** | `http://localhost:5080/scalar/v1` | Interactive OpenAPI 3.1 explorer |
| **Health Checks** | `http://localhost:5080/health` | Live status of Control Plane DB, Academy DB, and Redis |
| **Mailpit Web Inbox** | `http://localhost:8025` | Captures all local welcome/email-verification, password-reset & security-alert emails |
| **Seq Structured Logs** | `http://localhost:5341` | Real-time Serilog structured logs & TraceIds |

---

## Development Seed Credentials & IDs

When `ASPNETCORE_ENVIRONMENT=Development`, `DevelopmentIamSeeder` and `DevelopmentLmsSeeder` automatically seed starter data (idempotently on every boot):

| Identity Plane | Email | Password | Context Scope ID |
| :--- | :--- | :--- | :--- |
| **Platform IAM** | `platform.admin@cohesio.local` | `DevPlatform!2026` | Global Platform |
| **Tenant IAM** | `tenant.admin@cohesio.local` | `DevTenant!2026` | Tenant: `11111111-1111-1111-1111-111111111111` |
| **Academy IAM** | `academy.admin@cohesio.local` | `DevAcademy!2026` | Academy: `22222222-2222-2222-2222-222222222222` |

Other seeded IDs:
- **Default Branch ID:** `33333333-3333-3333-3333-333333333333` (`Main Campus`)
- **Default Plan:** `Pro Academy Plan` (`10` Academies, `20` Branches/Academy, `5000` Users)

### Testing Email Confirmation Locally
1. Provision a new user from the React Console with **"Require email confirmation"** enabled (default).
2. The account is created in `Pending` status and signing in before confirmation returns `403 EmailNotVerified`.
3. Open **Mailpit (`http://localhost:8025`)** — you will see the Welcome & Verification email delivered by the Outbox worker.
4. Click **"Verify Email Address"** (opens `http://localhost:5173/verify-email?...`) or paste the single-use token into the **Verify Email** tab on the login page.
5. Sign in with the newly verified account.

---

## Running Automated Tests & API Testing

### .NET Test Suite (41 Test Projects)
```bash
dotnet test Cohesio.slnx
```

### Frontend Production Build Check
```bash
cd frontend
npm run build
```

### Postman Collection
Import both files from `docs/07-api/postman/` into Postman:
- [Cohesio.postman_collection.json](docs/07-api/postman/Cohesio.postman_collection.json) (`65` documented requests with auto-token capture)
- [Cohesio.local.postman_environment.json](docs/07-api/postman/Cohesio.local.postman_environment.json)

---

## Moving from Local Development to a Real Domain (Production Checklist)

When you are ready to deploy Cohesio behind a real domain (e.g., `app.yourdomain.com`, `api.yourdomain.com`, and `*.yourdomain.com` for white-label academies), update the following configuration values via environment variables or a secret manager (never commit production secrets):

1. **Environment & Seeders:**
   - Set `ASPNETCORE_ENVIRONMENT=Production` (automatically disables `DevelopmentDatabaseMigrator`, `DevelopmentIamSeeder`, `DevelopmentLmsSeeder`, Scalar public exposure, and `LogTokensInDevelopment`).
2. **JWT Signing Keys (3 separate 256-bit+ cryptographically random secrets):**
   - `Cohesio__Iam__Authentication__Platform__SigningKey`
   - `Cohesio__Iam__Authentication__Tenant__SigningKey`
   - `Cohesio__Iam__Authentication__Academy__SigningKey`
3. **Frontend URL & CORS:**
   - Set `Cohesio__Iam__Email__FrontendBaseUrl=https://app.yourdomain.com` (used in verification and password-reset links).
   - Set `Cohesio__Cors__AllowedOrigins__0=https://app.yourdomain.com` (and any custom academy origins).
   - Build `frontend/` with `VITE_API_BASE_URL=https://api.yourdomain.com` (`npm run build` outputs static assets to `frontend/dist/`).
4. **HTTPS & Cookies:**
   - Terminate TLS (HTTPS) at your reverse proxy (Nginx / Caddy / Cloudflare / Traefik) and forward `X-Forwarded-Proto` & `X-Forwarded-For` headers so `HttpOnly; Secure; SameSite=Strict` refresh cookies work properly.
5. **Real Transactional Email (SMTP):**
   - Replace Mailpit settings (`Cohesio__Email__Host`, `Port`, `UseSsl`, `Username`, `Password`, `FromAddress`, `FromName`) with your real provider (Postmark, Resend, Amazon SES, SendGrid, or Mailgun).
6. **Per-Academy Databases & Subdomain Routing:**
   - Point `ConnectionStrings__ControlPlane` and `ConnectionStrings__Redis` to managed PostgreSQL and Redis instances.
   - Register each dedicated Academy database connection string under `AcademyDatabases__<academyId>` (matching `AcademyDatabaseRegistration` created by Tenancy).
   - Configure wildcard DNS (`*.yourdomain.com`) pointing to your frontend/proxy so `GET /api/v1/public/academies/resolve?hostname={host}` resolves each Academy automatically.

---

## Documentation Index

- **Master Documentation Index:** [docs/README.md](docs/README.md)
- **Full System Business Logic & Frontend Integration Handbook:** [docs/03-architecture/cohesio-system-business-logic-and-integration-guide.md](docs/03-architecture/cohesio-system-business-logic-and-integration-guide.md)
- **IAM Engineering Changelog (`v1.0` – `v1.7`):** [docs/09-engineering/iam/changelog.md](docs/09-engineering/iam/changelog.md)
- **Business Modules Changelog (`v1.0` – `v2.1`):** [docs/09-engineering/modules/changelog.md](docs/09-engineering/modules/changelog.md)
- **Implemented PostgreSQL Schemas & ER Diagrams:**
  - [IAM Schema](docs/08-data/iam-implemented-database-schema.md)
  - [Business Modules Schema](docs/08-data/modules-implemented-database-schema.md)
- **Local Development & Operations Guide:** [docs/12-operations/local-development-guide.md](docs/12-operations/local-development-guide.md)

---

## License

MIT. See [LICENSE](LICENSE).

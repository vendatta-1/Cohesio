# Cohesio Local Development & Operations Guide

**Document ID:** COH-OPS-LOCAL-DEV  
**Version:** 1.2  
**Status:** Under Review  
**Date:** 2026-12-30  
**Related Standard:** [Docker Development Environment Standard](technical-baseline/docker-development-environment-standard.md)

---

## 1. Prerequisites

- **.NET 10 SDK** (`dotnet --version`)
- **Docker Engine + Docker Compose v2** (`docker compose version`)
- **EF Core CLI** (`dotnet ef --version`)

---

## 2. Starting Local Infrastructure (PostgreSQL 18 + Redis 7.4)

1. Copy the local environment template (never commit `.env`):
   ```bash
   cp .env.example .env
   ```
2. Start PostgreSQL 18 and Redis 7.4:
   ```bash
   docker compose up -d
   ```
   This starts:
   - `cohesio-postgres` (`postgres:18-alpine`, `127.0.0.1:5432`) initialized with **two separate databases** via [`docker/postgres/init-databases.sql`](../../docker/postgres/init-databases.sql):
     - `cohesio_control_plane` (Control Plane: `platform_iam` + `tenant_iam` schemas)
     - `cohesio_academy_dev` (Academy Data Plane: `academy_iam` schema)
   - `cohesio-redis` (`redis:7.4-alpine`, `127.0.0.1:6379`) with AOF persistence enabled.
   - `cohesio-seq` (`datalust/seq:2024.3`, UI at `http://localhost:5341`, ingestion at `http://localhost:5342`) for structured log inspection.
   - `cohesio-mailpit` (`axllent/mailpit:latest`, SMTP at `127.0.0.1:1025`, Web Inbox UI at `http://localhost:8025`) capturing all Outbox-dispatched transactional emails (email verification, password reset, security alerts) locally.

3. Verify container health:
   ```bash
   docker compose ps
   ```

---

## 3. Applying EF Core PostgreSQL Migrations

Apply migrations to each isolated `DbContext` explicitly:

```bash
# 1. Platform IAM -> cohesio_control_plane (schema: platform_iam)
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/IAM/Cohesio.IAM.Infrastructure/Cohesio.IAM.Infrastructure.csproj \
  --startup-project src/API/Cohesio.Api/Cohesio.Api.csproj \
  --context PlatformIamDbContext

# 2. Tenant IAM -> cohesio_control_plane (schema: tenant_iam)
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/IAM/Cohesio.IAM.Infrastructure/Cohesio.IAM.Infrastructure.csproj \
  --startup-project src/API/Cohesio.Api/Cohesio.Api.csproj \
  --context TenantIamDbContext

# 3. Academy IAM -> cohesio_academy_dev (schema: academy_iam)
ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/IAM/Cohesio.IAM.Infrastructure/Cohesio.IAM.Infrastructure.csproj \
  --startup-project src/API/Cohesio.Api/Cohesio.Api.csproj \
  --context AcademyIamDbContext
```

---

## 4. Running `Cohesio.Api` & Scalar Interactive API Reference

### Option A — Local `dotnet run` (Recommended for Development)
```bash
dotnet run --project src/API/Cohesio.Api/Cohesio.Api.csproj
```
- **Scalar Interactive UI:** `http://localhost:5080/scalar/v1`
- **OpenAPI 3.1 JSON:** `http://localhost:5080/openapi/v1.json`
- **Live Health Check (PostgreSQL Control Plane + Academy DB + Redis):** `http://localhost:5080/health`
- **Seq Structured Logs UI:** `http://localhost:5341`
- **Mailpit Local Email Inbox UI:** `http://localhost:8025` (captures Outbox-delivered verification, password-reset, and security-alert emails)
- **Rolling File Logs:** `logs/cohesio-YYYYMMDD.log` (host) or named Docker volume `cohesio_api_logs` (`/app/logs/cohesio-YYYYMMDD.log`)

### Option B — Full Stack in Docker Compose
```bash
docker compose --profile full up --build -d
```

---

## 4.5 Development Day-0 Bootstrap Accounts & Token Logging

When running in `ASPNETCORE_ENVIRONMENT=Development` with `Cohesio:DevelopmentSeed:Enabled = true` (enabled by default in `appsettings.Development.json`, **always disabled outside `Development`**), `DevelopmentIamSeeder` idempotently seeds all three permission catalogs, system admin roles, and starter admin accounts on startup (after EF Core migrations have been applied):

| Context | Starter Admin Email | Dev Password | Default Context ID | Sign-In Endpoint |
|---|---|---|---|---|
| **Platform IAM** | `platform.admin@cohesio.local` | `DevPlatform!2026` | *(none — Platform-wide)* | `POST /api/platform/v1/auth/sign-in` |
| **Tenant IAM** | `tenant.admin@cohesio.local` | `DevTenant!2026` | `TenantId: 11111111-1111-1111-1111-111111111111` | `POST /api/v1/tenant-iam/auth/sign-in` |
| **Academy IAM** | `academy.admin@cohesio.local` | `DevAcademy!2026` | `AcademyId: 22222222-2222-2222-2222-222222222222` | `POST /api/v1/academy/iam/academies/22222222-2222-2222-2222-222222222222/auth/login` |

**Quick Start in Scalar (`http://localhost:5080/scalar/v1`):**
1. Call one of the sign-in endpoints above and copy the returned `tokens.accessToken`.
2. Paste it into Scalar's **Bearer** authentication box.
3. Call `POST /api/platform/v1/operators/provision`, `POST /api/v1/tenant-iam/accounts/provision`, or `POST /api/v1/academy/iam/academies/{academyId}/accounts/provision` to create additional credentialed users.
4. For browser cookie testing, add request header `X-Auth-Transport: cookie` to receive the refresh token in an `HttpOnly; SameSite=Strict` cookie instead of JSON.
5. In `Development`, `OutboxAuthNotificationDispatcher` persists every verification/reset/alert notification into `outbox_messages`, the background Outbox worker delivers the rendered HTML + plain-text email to **Mailpit** (`http://localhost:8025`), and when `Cohesio:Iam:Email:LogTokensInDevelopment` is `true`, tokens also print to Console & Seq (`http://localhost:5341`).
6. To test **Pass 2 Third-Party OAuth** locally, enable `Cohesio:Iam:ExternalAuth:Google` (`Enabled`, `ClientId`) or `Cohesio:Iam:ExternalAuth:GitHub` (`Enabled`, `ClientId`, `ClientSecret`, `AllowedRedirectUris`) via User Secrets.

---

## 5. Secrets Management

Never commit production connection strings or JWT signing keys. Override local development defaults with .NET User Secrets:
```bash
dotnet user-secrets init --project src/API/Cohesio.Api/Cohesio.Api.csproj
dotnet user-secrets set "Cohesio:Iam:Authentication:Platform:SigningKey" "<your-32+-byte-dev-key>" --project src/API/Cohesio.Api/Cohesio.Api.csproj
```

---

## 6. Resetting Local Development Data

```bash
docker compose down -v
docker compose up -d
```
Then re-run the three `dotnet ef database update` commands in Section 3.

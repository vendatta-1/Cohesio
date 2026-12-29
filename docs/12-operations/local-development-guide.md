# Cohesio Local Development & Operations Guide

**Document ID:** COH-OPS-LOCAL-DEV  
**Version:** 1.0  
**Status:** Under Review  
**Date:** 2026-12-29  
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
- **Rolling File Logs:** `logs/cohesio-YYYYMMDD.log` (host) or named Docker volume `cohesio_api_logs` (`/app/logs/cohesio-YYYYMMDD.log`)

### Option B — Full Stack in Docker Compose
```bash
docker compose --profile full up --build -d
```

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

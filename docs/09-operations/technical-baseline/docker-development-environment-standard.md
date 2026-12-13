# Docker Development Environment Standard

**Status:** Accepted baseline

## 1. Purpose

Define a repeatable local development environment using Docker Compose.

## 2. Principles

The development environment must:
- Be reproducible.
- Keep application configuration explicit.
- Avoid production secrets.
- Support database initialization and migrations.
- Support integration tests.
- Reflect Control Plane and Academy database separation.
- Avoid introducing unnecessary infrastructure.

## 3. Initial services

The initial local environment should include:

| Service | Purpose |
|---|---|
| PostgreSQL 18 | Control Plane and Academy databases |
| Cohesio API Host | Main application |
| Optional Seq | Local structured log inspection |
| Optional OpenTelemetry collector | Local telemetry collection |

PostgreSQL may run as one local container with separate databases for Control Plane and Academy development.

This is a local convenience only. It does not remove logical or deployment isolation requirements.

Redis, RabbitMQ, Quartz and Hangfire are not required for the initial environment.

## 4. Database setup

The local PostgreSQL instance should provide:
- Control Plane database.
- At least one Academy database.
- Separate database users or privileges where practical.
- Persistent development volume.
- Health check.
- Configurable credentials through local environment configuration.

Do not use production credentials.

Do not expose PostgreSQL publicly by default.

## 5. Docker Compose

The repository should contain a Compose definition for the required development services.

Requirements:
- Explicit image versions.
- Health checks.
- Named volumes for persistent development data.
- Environment-variable configuration.
- No committed secrets.
- Clear service dependencies.
- Restart behavior suitable for development.
- Documented ports.

Do not use floating `latest` tags for foundational infrastructure.

## 6. API Host

The API Host should be runnable:
- Through Rider or `dotnet run`.
- Through Docker Compose.
- In CI.

The API Host must not require optional observability services to function.

## 7. Local configuration

Use .NET User Secrets or local environment variables for:
- Database connection strings.
- OpenIddict development keys.
- Google OAuth client credentials.
- GitHub OAuth client credentials.
- External service credentials.

Local callback URLs must be registered with the relevant provider applications.

Never commit secrets or copy production credentials into local configuration.

## 8. Data initialization

Development seed data must be:
- Deterministic.
- Explicitly development-only.
- Safe to rerun.
- Clearly separated from production initialization.

Do not seed hidden Platform operator credentials or reusable production accounts.

## 9. Migrations

Developers must be able to apply migrations using documented commands.

Production startup must not automatically execute arbitrary pending destructive migrations.

Migration execution should be a controlled deployment operation.

## 10. Logs and telemetry

Local developers should be able to inspect:
- API logs.
- Database logs when needed.
- Request traces when telemetry is enabled.
- Outbox processing status.
- Background worker failures.

Optional Seq or telemetry services must be easy to disable.

## 11. Container image standards

Production images should:
- Use supported .NET 10 runtime images.
- Use multi-stage builds.
- Run as a non-root user where supported.
- Include only required runtime artifacts.
- Avoid embedding secrets.
- Expose only required ports.
- Be scanned for vulnerabilities.
- Use immutable image tags or digests in deployment.

## 12. Developer documentation

Document:
- Required tools.
- Docker Compose startup.
- Local configuration.
- Database creation.
- Migration commands.
- API startup.
- Test execution.
- Troubleshooting.
- Resetting local development data.

## 13. Future evolution

Add separate worker containers only when background workload isolation or independent scaling is needed.

Add Redis, RabbitMQ or a scheduler only through an approved architecture change.

## 14. Related standards

- Runtime, Framework and Language Standard
- Database and EF Core Persistence Standard
- Configuration, Logging and Observability Standard
- CI/CD Build and Quality Gates Standard

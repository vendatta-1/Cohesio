# Configuration, Logging and Observability Standard

**Status:** Accepted baseline

## 1. Purpose

Define configuration ownership, environment separation, structured logging, tracing, metrics and operational diagnostics.

## 2. Configuration principles

Configuration must be:
- Environment-specific.
- Validated at startup where appropriate.
- Strongly typed for application options.
- Free of committed secrets.
- Explicit about required and optional values.

Use the standard .NET configuration system.

Configuration sources may include:
- `appsettings.json`.
- `appsettings.{Environment}.json`.
- Environment variables.
- .NET User Secrets for local development.
- Protected production secret stores.

Do not store production secrets in source-controlled configuration files.

## 3. Options validation

Use typed options classes.

Validate required configuration during startup.

Invalid critical configuration must prevent the application from starting rather than silently using insecure defaults.

Use named options where separate modules or external providers require different settings.

## 4. Secret categories

Protect:
- Database credentials.
- OpenIddict signing and encryption keys.
- Data Protection keys.
- Google OAuth client secrets.
- GitHub OAuth client secrets.
- SMTP or communication credentials.
- External API credentials.
- Deployment credentials.

Never log secret values.

## 5. Environment separation

Maintain distinct configuration for:
- Development.
- Test.
- Staging.
- Production.

Provider registrations, callback URLs, database connections and cryptographic keys must not be reused casually between environments.

Production must not use development signing keys or development database credentials.

## 6. Logging

Use Microsoft.Extensions.Logging as the application logging abstraction.

Logs must be structured.

Preferred log properties:
- Timestamp.
- Severity.
- Environment.
- Service/application identity.
- Module.
- TraceId.
- SpanId.
- CorrelationId.
- Operation name.
- Outcome.
- Duration.

Avoid logging:
- Passwords.
- Access or refresh tokens.
- OAuth authorization codes.
- API keys.
- Connection strings.
- Sensitive personal data.
- Full request bodies by default.

## 7. Logging ownership

Middleware logs HTTP request lifecycle information.

Application behaviors log use-case execution.

Infrastructure components log external system and persistence operations.

Domain code must not depend on logging frameworks.

Do not duplicate the same event at every layer.

## 8. Correlation and tracing

Use OpenTelemetry-compatible distributed tracing.

Every request should have trace context.

Propagate trace context across:
- HTTP calls.
- Outbox messages.
- Background processing.
- Integration event consumption.

Use correlation and causation identifiers in integration messaging.

Do not assume a trace remains available forever; persist business correlation identifiers where long-running workflows require them.

## 9. Metrics

Collect operational metrics for:
- Request count and duration.
- HTTP status distribution.
- Rate-limit rejections.
- Database operation duration.
- Connection pool pressure.
- Outbox backlog and oldest pending message age.
- Inbox processing outcomes.
- Retry and dead-letter counts.
- Background worker health.
- Authentication and authorization outcomes where safe.

Metric labels must remain bounded. Do not use user IDs, emails, tokens or arbitrary resource identifiers as metric labels.

## 10. Health checks

Provide separate health concepts:
- Liveness: process is running.
- Readiness: application can accept required traffic.
- Dependency health: required dependencies are reachable.

Do not make liveness fail merely because an optional integration is unavailable.

Health endpoints must not expose credentials, connection strings or sensitive infrastructure details.

## 11. Seq

Seq may be used as an optional development and operations log backend.

Application code must not depend directly on Seq APIs.

OpenTelemetry and Microsoft logging abstractions remain the application-level observability boundary.

## 12. Error reporting

Unexpected exceptions must be logged once at the appropriate boundary with trace information.

Public responses must not expose stack traces or internal exception details.

Expected business failures should use Result contracts and should not be logged as unexpected system errors.

## 13. Retention and privacy

Define log retention according to operational, security and privacy requirements.

Restrict access to logs.

Avoid indefinite retention of sensitive authentication and user activity data.

## 14. Related standards

- API Authentication and Security Standard
- Exception Handling and Error Infrastructure Standard
- Outbox and Inbox Implementation Standard
- Docker Development Environment Standard

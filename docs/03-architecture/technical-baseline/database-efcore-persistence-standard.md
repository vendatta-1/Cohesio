# Database and EF Core Persistence Standard

**Status:** Accepted baseline

## 1. Purpose

Define the database platform, EF Core usage, schema ownership, migrations, concurrency and persistence rules for Cohesio.

## 2. Database platform

- PostgreSQL 18.
- EF Core 10.
- Npgsql EF Core provider 10.x.
- UUID identifiers.
- UTC timestamps.
- Relational constraints for enforceable invariants.

PostgreSQL patch updates are permitted after compatibility testing. Major-version upgrades require a planned migration.

## 3. Database topology

Cohesio has a Control Plane database and separate Academy databases.

### Control Plane database

Owns:
- Platform IAM.
- Tenant Administration IAM.
- Tenant registration and lifecycle.
- Academy registration and lifecycle metadata.
- Subscription and billing records.
- Domain registration and verification.
- Academy database provisioning metadata.
- AcademyUserDirectory projections.
- Control Plane operational records.

### Academy database

Each Academy database owns its local:
- Academy IAM.
- People and profiles.
- Branches and organizational data.
- Catalog and curriculum.
- Course offerings and cohorts.
- Enrollments.
- Learning activity.
- Assessments and grading.
- Academy-local communication and other module data.

The application may initially run these databases through the same deployment environment, but their ownership boundaries remain explicit.

## 4. Schema ownership

Modules own their persistence models and tables.

A module must not:
- Modify another module's tables directly.
- Use another module's DbContext to bypass its contracts.
- Create cross-module repository dependencies.
- Depend on another module's internal entity mapping.

Where modules share one physical PostgreSQL database, schema ownership remains logical and enforced through project boundaries and migration ownership.

Separate databases remain the target for Academy isolation.

## 5. EF Core usage

EF Core is the default persistence framework.

Use:
- Explicit entity configurations through `IEntityTypeConfiguration<T>`.
- Explicit DbContext ownership.
- AsNoTracking for read-only queries where appropriate.
- Projection into query DTOs.
- Async database operations.
- CancellationToken propagation.
- Explicit transaction boundaries for multi-aggregate operations.

Avoid:
- Lazy loading by default.
- Returning tracked entities from Application use cases.
- Exposing IQueryable across module boundaries.
- Unbounded Include graphs.
- Generic repositories that hide important query behavior.
- Client-side evaluation of large database queries.

## 6. Strongly typed IDs

All meaningful aggregate-root and entity IDs use distinct Guid-backed strongly typed IDs.

Examples:
- CourseId.
- CourseVersionId.
- AcademyId.
- BranchId.
- PersonId.
- CourseOfferingId.
- CohortId.

EF Core mappings convert these value types to PostgreSQL UUID columns.

IDs must not be interchangeable merely because their underlying storage type is Guid.

## 7. Entity and audit mapping

Persisted domain entities follow the shared BaseEntity and AggregateRoot standards.

Common audit fields:
- CreatedAtUtc.
- CreatedBy.
- ModifiedAtUtc.
- ModifiedBy.

ActorReference must preserve identity context information.

Audit population is centralized through the approved persistence infrastructure component, such as an EF Core SaveChangesInterceptor or equivalent.

The persistence layer must preserve creation metadata during updates.

Security-sensitive actions require dedicated immutable audit records. Entity audit fields alone are not a complete audit trail.

## 8. Date and time

Persist timestamps using PostgreSQL `timestamp with time zone` (`timestamptz`) and application-level DateTimeOffset values.

Rules:
- Persist instants in UTC.
- Convert to local time only for presentation or explicitly timezone-aware scheduling.
- Store the relevant IANA timezone identifier for recurring schedules and local-time interpretation.
- Never infer a user's timezone from a server's local clock.
- Use an injected clock abstraction for deterministic tests.

## 9. Concurrency

Do not assume SQL Server `rowversion` semantics.

Use explicit application-managed `long` concurrency tokens where aggregate concurrency is required.

Concurrency tokens must:
- Be incremented through controlled persistence behavior.
- Be included in update predicates.
- Cause a recognizable concurrency failure when stale.
- Be tested against PostgreSQL.

PostgreSQL provider-specific mechanisms may be evaluated later, but domain and Application contracts must not depend on provider-specific token types.

## 10. Constraints and indexes

Use database constraints for invariants that can be expressed reliably in PostgreSQL:
- Primary keys.
- Foreign keys within module ownership.
- Unique constraints.
- Check constraints.
- Partial unique indexes where appropriate.
- Not-null constraints.

Application logic must still enforce business rules that cannot be represented safely by a database constraint.

Cross-module references are validated through module contracts. Do not create cross-module foreign keys merely because modules share a physical database.

## 11. Referential integrity and deletion

Do not use broad cascade deletion for historical academic or financial records.

Use explicit lifecycle transitions and archival behavior.

Physical deletion is exceptional and must follow retention, legal, privacy and audit policies.

Foreign-key delete behavior must be selected deliberately for each relationship.

## 12. JSONB

Use JSONB only for genuinely flexible or provider-specific configuration.

Do not store core relational business concepts in opaque JSON documents merely to avoid modeling them.

Schedules, memberships, assignments, financial records and lifecycle state must remain queryable and relational where appropriate.

## 13. Migrations

Each module owns its migration responsibility.

Migration rules:
- Migrations must be reviewed.
- Migration names must describe the change.
- Destructive changes require explicit data-migration and rollback planning.
- Production migration execution must be controlled.
- Startup must not blindly apply destructive production migrations.
- Migration order must respect dependencies and database ownership.
- Migration scripts must be tested against representative database states.

## 14. Read models

Queries may use projections and optimized read models.

A read model:
- Is owned by the module that provides the query.
- Must not become an unauthorized write path.
- Must document consistency expectations.
- May be rebuilt when it is a derived projection.
- Must not become an alternative source of truth.

## 15. Outbox and Inbox persistence

Outbox and Inbox records are persisted in the same database transaction as the state they represent.

Each module owns its own message persistence and processing behavior.

Required capabilities:
- Stable message IDs.
- Message type and schema version.
- Creation and processing timestamps.
- Attempt count.
- Next-attempt timestamp.
- Status.
- Error classification.
- Correlation and causation identifiers.
- Safe concurrent claiming.
- Retention and archival policy.

See the Outbox and Inbox Implementation Standard.

## 16. Database security

- Use least-privilege database accounts.
- Separate migration privileges from runtime privileges where practical.
- Do not use database superuser credentials in application configuration.
- Encrypt network connections in production.
- Protect backups and restore access.
- Keep credentials outside source control.
- Restrict direct production database access.
- Audit privileged database operations.

## 17. Testing

Persistence integration tests must use PostgreSQL through Testcontainers or an equivalent isolated PostgreSQL environment.

Test:
- Migrations.
- Strongly typed ID conversions.
- Constraints and partial indexes.
- Concurrency.
- Transactions and rollback.
- Audit population.
- Outbox atomicity.
- Query projections.
- Referential integrity.

## 18. Related standards

- Domain Events and Dispatch Standard
- Unit of Work and Transaction Management Standard
- Outbox and Inbox Implementation Standard
- BuildingBlocks Implementation and Dependency Standard

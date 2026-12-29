# BuildingBlocks.Infrastructure

## 1. Purpose

`Cohesio.BuildingBlocks.Infrastructure` contains reusable technical
implementations shared across Cohesio modules.

It implements infrastructure contracts defined by the Application
layer and provides common technical functionality.

Each module remains responsible for its own business requirements,
DbContext, database, and migrations.

## 2. Implemented Components

### 2.1 Current Actor

**Purpose:** Provides information about the currently executing actor.

Responsibilities:
- Resolve the current actor.
- Provide actor information to infrastructure components.
- Support auditing.

**Status:** Implemented.

### 2.2 Auditing

**Purpose:** Maintain audit information for persisted entities.

Responsibilities:
- Populate creation audit information.
- Populate modification audit information.
- Populate deletion audit information where applicable.
- Use the current actor and clock abstractions.

**Status:** Implemented.

### 2.3 Clock

**Purpose:** Provide a consistent source of UTC time.

Implementation:
- `IClock`
- `SystemClock`

Responsibilities:
- Provide current UTC time.
- Avoid direct system-clock dependencies.
- Support testing of time-dependent behavior.

**Status:** Implemented.

### 2.4 Unit of Work

**Purpose:** Provide a common persistence operation.

Existing contract:
- `IUnitOfWork`
  - `SaveChangesAsync`

Responsibilities:
- Persist pending changes through the module's DbContext.

Design decisions:
- Do not expose DbContext through IUnitOfWork.
- Do not add transaction abstractions without a demonstrated requirement.
- Each module owns its persistence context.

**Status:** Implemented.

### 2.5 Domain Event Dispatcher

**Purpose:** Dispatch domain events to their registered handlers.

Responsibilities:
- Resolve registered handlers.
- Dispatch events.
- Keep dispatching logic out of application use cases.

**Status:** Implemented.

### 2.6 Redis Cache

**Purpose:** Provide distributed caching functionality.

Responsibilities:
- Retrieve cached values.
- Store cached values.
- Remove cached values.
- Support expiration.

Design decisions:
- Redis is used for caching.
- Redis is not used for durable messaging.
- Redis is not used as the idempotency database.

**Status:** Implemented.

### 2.7 Idempotency Store

**Purpose:** Prevent duplicate execution of operations submitted with
the same idempotency key and request content.

Existing Application contracts:
- `IIdempotencyStore`
- `IdempotencyRequest`
- `IdempotencyRecord`
- `IdempotencyAcquisitionResult`
- `IdempotencyScope`
- `IdempotencyStatus`
- `IdempotencyHashAlgorithm`

Supported statuses:
- `Processing`
- `Completed`
- `Failed`

Acquisition results:
- `Acquired`
- `AlreadyCompleted`
- `AlreadyProcessing`
- `Conflict`
- `Failed`

Responsibilities:
- Attempt to acquire an idempotency record.
- Detect existing requests.
- Detect request-hash conflicts.
- Store completed responses.
- Preserve failed records.

Design decisions:
- Records belong to the relevant module database.
- Redis is not used for durable idempotency.
- The backend owns idempotency behavior.
- Failed records are not automatically deleted.
- Purchase-specific workflows are not part of this generic store.

**Status:** Implementation provided; module DbContext integration,
database concurrency, and failure behavior require verification.

## 3. Deferred Components

### 3.1 Outbox

**Status:** Not implemented.

Will be considered when a real module requires reliable outgoing
integration-event delivery.

### 3.2 Inbox

**Status:** Not implemented.

Will be considered when a real module requires reliable incoming
message deduplication and processing.

### 3.3 Integration Event Transport

**Status:** Not implemented.

Existing Application contracts:
- `IIntegrationEventTranslator<TDomainEvent>`
- `IIntegrationEventHandler<TIntegrationEvent>`

Their infrastructure requirements will be determined when an actual
cross-module integration scenario exists.

### 3.4 Background Processing

No generic background-processing framework is planned.

Background services will be introduced only when an actual requirement
exists.

## 4. Architectural Boundaries

| Layer | Responsibility |
|---|---|
| Domain | Business models and rules |
| Application | Use cases and abstractions |
| Infrastructure | Technical implementations |
| Presentation | HTTP endpoints and API responses |

### Database ownership

- Each module owns its DbContext.
- Each module owns its database migrations.
- BuildingBlocks does not introduce a global DbContext.
- Shared implementations must support module-owned persistence
  contexts where required.

### Dependency direction

Infrastructure implements contracts defined in the appropriate
inner layers.

Module-specific business logic stays inside its owning module.

## 5. Current Status

| Component | Status |
|---|---|
| Current Actor | Implemented |
| Auditing | Implemented |
| Clock | Implemented |
| Unit of Work | Implemented |
| Domain Event Dispatcher | Implemented |
| Redis Cache | Implemented |
| Idempotency Store | Implemented, verification pending |
| Outbox | Deferred |
| Inbox | Deferred |
| Event Transport | Deferred |
| Generic Background Processing | Not planned |

## 6. Testing Strategy

| Component | Required verification |
|---|---|
| Current Actor | Actor resolution and missing actor behavior |
| Auditing | Creation, modification, deletion metadata |
| Clock | UTC behavior and test substitution |
| Unit of Work | SaveChanges delegation |
| Domain Event Dispatcher | Handler resolution and dispatch |
| Redis Cache | Get, Set, Remove, expiration, serialization |
| Idempotency Store | Acquisition, duplicates, conflicts, completion, failure, concurrency |

Use PostgreSQL and Redis integration tests where necessary.

Idempotency requires database-level concurrency tests to verify
unique constraints and concurrent acquisition behavior.

Inbox and Outbox tests will be introduced only after implementation.

## 7. Next Phase

The next development phase is IAM.

IAM will determine whether additional shared infrastructure is needed.
Reusable implementations will be moved into BuildingBlocks only when
a real requirement justifies them.

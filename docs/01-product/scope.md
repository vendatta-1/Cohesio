# Cohesio Product Scope

## 1. Purpose

This document defines the high-level product scope of Cohesio.

The Master SRS and individual module SRS documents remain authoritative for detailed functional and non-functional requirements.

## 2. In Scope

### 2.1 Platform Management

- Platform operator identity and access management.
- Platform-level administrative operations.
- Platform security and audit capabilities.
- Controlled access to customer-related operations.

### 2.2 Tenancy

- Tenant registration and management.
- Academy ownership and lifecycle management.
- Academy provisioning.
- Academy domain management.
- Tenant and academy lifecycle coordination.

### 2.3 Identity and Access Management

Cohesio separates identity into three contexts:

- Platform IAM.
- Tenant IAM.
- Academy IAM.

Each context has its own identity ownership and authorization boundaries.

### 2.4 Subscription and Billing

- Subscription plan management.
- Tenant-level subscription ownership.
- Subscription lifecycle.
- Payment provider integration.
- Subscription entitlements.
- Commercial lifecycle management.

### 2.5 People

- People and profile management.
- Association between people and accounts.
- Identity resolution according to approved rules.
- Integration with identity modules.

### 2.6 Catalog and Curriculum

- Course catalog management.
- Learning path management.
- Curriculum organization.
- Catalog and curriculum relationships.

### 2.7 Course Offerings

- Making courses available within an academy.
- Configuring availability within branches.
- Managing offering-related rules.
- Integration with Catalog and Curriculum.

### 2.8 Shared Technical Foundation

- Domain primitives and entities.
- Application results and messaging contracts.
- Validation and execution behaviors.
- Persistence and transaction abstractions.
- Domain event and integration event foundations.
- Idempotency and reliable message processing.

### 2.9 Operations

- Development environment.
- Build and quality automation.
- Deployment foundations.
- Operational monitoring and maintenance.

## 3. Organizational Scope

The platform follows:

Tenant → Academy → Branch

An academy operates with an independent database and identity context.

The Control Plane maintains central platform metadata and coordinates academy provisioning and lifecycle operations.

## 4. Out of Scope for the Initial Foundation

The following are not assumed to be part of the initial implementation unless approved by requirements or a later decision:

- Independent deployment of every module.
- A separate API host for every module.
- Cross-academy distributed transactions.
- Direct cross-academy database queries.
- Redis-based infrastructure requirements.
- RabbitMQ-based messaging infrastructure.
- Distributed messaging infrastructure before it is needed.
- Arbitrary direct access by platform operators to customer databases.
- Physical deletion of retained tenant or academy lifecycle records without an approved retention policy.

These exclusions do not prevent future implementation when supported by explicit requirements and architecture decisions.

## 5. External Integrations

External integrations are introduced through explicit contracts and controlled adapters.

Examples include:

- Payment providers.
- External authentication providers.
- Email delivery services.
- Other approved third-party services.

No external provider should become an implicit owner of Cohesio business rules.

## 6. Scope Authority

Use the following authority order when determining scope:

1. Approved Master SRS.
2. Approved module SRS.
3. Accepted architecture decisions.
4. Supporting architecture and domain documentation.
5. Implementation plans.

If documents conflict, the conflict must be resolved and documented rather than silently choosing one interpretation.

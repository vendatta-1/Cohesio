# ADR-0012: Academy Domain Resolution

| Property | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Decision Makers | Cohesio Architecture |
| Related | ADR-0002, Tenancy Domain Model, Tenancy Lifecycle |

## Context

Academies operate through their own domains while sharing the initial
Cohesio application runtime.

The platform must identify the Academy associated with an incoming
request without treating a hostname as proof of authorization.

Domains can change, aliases can exist, and domain ownership must be
verified before activation.

## Decision

Use Academy domain assignments as routing identifiers.

Each Academy:

- Has one primary active domain.
- May have multiple verified active aliases.
- Retains a stable AcademyId independent of its domain.
- Must have a verified domain before normal domain-based routing.

Domain resolution must:

1. Normalize the incoming hostname.
2. Resolve it against trusted server-side domain registration.
3. Identify the associated Academy.
4. Verify that the domain assignment is active.
5. Evaluate Academy and Tenant availability.
6. Establish a trusted server-side Academy context.

Unknown, unverified, reserved, released, or inactive domains must
not resolve to an operational Academy context.

A hostname supplied by a client must never select an arbitrary
database or establish authorization.

Authentication and authorization remain separate from domain
resolution.

## Domain Reservation

After the Tenant's paid-through subscription expiration date,
Academy domains follow a six-month reservation period.

Temporary suspension before the paid-through date does not start
the reservation countdown.

After the reservation period, a domain becomes eligible for
reassignment subject to fresh ownership verification and platform
policy.

Domain reservation does not imply deletion of the Academy or
its historical data.

## Consequences

### Positive

- Academy routing is independent of customer authentication.
- Domain changes do not change organizational identity.
- Multiple verified aliases are supported.
- Domain ownership and authorization remain separate.
- Domain reassignment is governed by an explicit lifecycle.

### Trade-offs

- Domain normalization and verification require dedicated workflows.
- Routing metadata must remain reliable and current.
- Domain changes require auditability and cache invalidation.

## Alternatives Rejected

### Domain as Academy Identity

Rejected because domains can change or be reassigned.

### Client-Supplied AcademyId as Trusted Context

Rejected because client-controlled identifiers cannot establish
trusted organizational context.

### Domain-Based Authorization

Rejected because possession of a hostname does not grant access
to Academy resources.

## Status

Accepted.

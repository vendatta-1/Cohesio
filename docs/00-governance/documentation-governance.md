# Documentation Governance

## Purpose

This repository is the single source of truth for Cohesio.

All product requirements, architectural decisions, technical specifications,
implementation guidance, and engineering references must be maintained here.

## Document Status

Every normative document must declare one of these statuses:

- Draft
- Under Review
- Approved
- Superseded

Only Approved documents define binding project requirements or decisions.

## Versioning

1. Important documents have explicit versions.
2. Approved versions are preserved.
3. Changes to approved requirements require documented change history.
4. Superseded documents remain available for historical reference.
5. Git history supplements, but does not replace, document versioning.

## Requirements Traceability

Requirements should have stable identifiers.

Requirements must be traceable to:
- Business capabilities
- Domain concepts
- Architecture modules
- API contracts where applicable
- Tests

## Architecture Decisions

Significant technical decisions must be recorded as Architecture Decision Records.

Each ADR must contain:
- Context
- Problem
- Decision
- Alternatives considered
- Consequences
- Status

Approved ADRs are not silently rewritten.

## AI-Assisted Contributions

AI-generated content is not automatically approved.

All generated requirements, designs, code, and references must be reviewed
for correctness, consistency, security, and compatibility with approved decisions.

## Documentation and Implementation

Documentation must evolve with implementation.

A feature is not considered complete when its code alone is finished.
Its requirements, relevant design, security considerations, and tests must
also be addressed.
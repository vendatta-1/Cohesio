# Domain Documentation Index

This directory documents Cohesio domain concepts and their relationships.

## Reference folders

| Folder | Responsibility |
|---|---|
| `entity/` | Entity, aggregate, value object, enum, persistence-object reference |
| `relationships/` | Domain relationships, aggregate boundaries, ownership, cardinality |
| `business-rules/` | Invariants, policies, eligibility, restrictions, calculations |

## How to use the three references

For every module:

1. Read its entity reference to understand the domain objects and their persisted representation.
2. Read its relationship reference to understand ownership, cardinality, and boundaries.
3. Read its business-rule catalogue to understand what must always be true.

These documents complement, and do not replace:
- SRS documents.
- Domain lifecycle documents.
- Application workflow documents.
- Integration contracts.
- Authorization models.
- Persistence and consistency standards.
- Testing strategies.

## Current documentation status

| Module | Entity reference | Relationships | Business rules |
|---|---|---|---|
| Tenancy | Baseline documented | Documented | Documented |
| Subscription & Billing | Partial detailed model | Boundary documented | Established rules + pending decisions |
| Catalog & Curriculum | Documented | Documented | Documented |
| Course Offerings | Documented | Documented | Documented |
| Platform IAM | Pending detailed domain design | Pending | Pending |
| Tenant Administration IAM | Pending detailed domain design | Pending | Pending |
| Academy IAM | Pending detailed domain design | Pending | Pending |
| People | Pending detailed domain design | Pending | Pending |
| Enrollment | Pending detailed domain design | Pending | Pending |
| Scheduling | Pending detailed domain design | Pending | Pending |
| Attendance | Pending detailed domain design | Pending | Pending |
| Assessments | Pending detailed domain design | Pending | Pending |
| Learning | Pending detailed domain design | Pending | Pending |
| Communication | Pending detailed domain design | Pending | Pending |
| Support | Pending detailed domain design | Pending | Pending |
| Infrastructure | Pending detailed domain design | Pending | Pending |

## Rules for future additions

- One module-specific document per reference type.
- Do not duplicate entire entity definitions in relationship documents.
- Do not duplicate business rules in entity documents.
- Link related SRS, lifecycle, application, integration, security, and testing documents.
- Clearly distinguish Accepted, Proposed, and Pending decisions.
- Do not invent entities or database objects to make a document appear complete.
- Do not introduce cross-module foreign keys merely because modules share a physical database.

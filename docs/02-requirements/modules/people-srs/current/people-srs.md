# People — Software Requirements Specification

| Field | Value |
|---|---|
| Document ID | COH-SRS-PEO |
| Version | 0.1 |
| Status | Draft |
| Date | 2026-12-11 |
| Module | People |
| Product | Cohesio |

## 1. Purpose

The People module manages human profiles and their Academy-local professional and educational identities.

It separates the representation of a person from authentication accounts, authorization assignments, and business participation records.

## 2. Scope

The module covers:

- Academy-local person records.
- Personal and contact information.
- Student profiles.
- Instructor profiles.
- Multiple professional and educational roles for one person.
- Relationships between Person records and Academy.Identity accounts.
- Person lifecycle and archival.
- Person-related search and retrieval.
- Controlled access to personal information.

The module does not own:

- Authentication credentials or sessions.
- Roles and permissions.
- Course enrollment.
- Career path enrollment.
- Class attendance.
- Assessment submissions or grades.
- Consortium membership.
- Joint Program admission or enrollment.
- Tenant, Academy, or Branch registration.

Those responsibilities belong to their respective modules.

## 3. Core Concepts

### 3.1 Person

A Person represents a human being known to an Academy.

A Person record is independent of authentication credentials.

A Person may exist without an Academy.Identity account.

A Person belongs to exactly one Academy database.

Person identifiers are local to their owning Academy and must not be treated as globally unique identities across Cohesio.

### 3.2 Student Profile

A Student Profile represents a person's student-related information within an Academy.

It may contain information such as:

- Student number.
- Academic status.
- Admission information.
- Academic classification.
- Relevant academic metadata.

A Student Profile does not itself represent course enrollment or program participation.

### 3.3 Instructor Profile

An Instructor Profile represents a person's teaching-related information within an Academy.

It may contain:

- Instructor number.
- Professional biography.
- Qualifications.
- Areas of expertise.
- Employment or engagement status.
- Relevant teaching metadata.

An Instructor Profile does not itself assign the person to a course or offering.

### 3.4 Multiple Profiles

One Person may have both a Student Profile and an Instructor Profile.

The system must not require separate Person records merely because the person performs different roles.

Additional professional or educational profiles may be introduced when justified by domain requirements.

## 4. Identity Integration

- Academy.Identity owns authentication accounts and credentials.
- People owns personal and role-specific profile information.
- A Person may exist without an Identity account.
- An Academy.Identity account may be associated with its corresponding Person record.
- The initial relationship is one Academy account to at most one Person and one Person to at most one Academy account.
- Linking an account to a Person must be an explicit, authorized operation.
- Creating a Person must not automatically create credentials.
- Creating an Identity account must not automatically grant business participation.
- Deactivating an Identity account must not automatically delete its Person record.
- Deleting or archiving a Person must not bypass Identity account lifecycle policies.

The same human may have independent Person records and accounts in different Academies.

No global Person or Academy-user identity is required.

## 5. Academy Isolation

- Each Academy owns its People data.
- Person records must be stored in the owning Academy database.
- An Academy must not directly query another Academy's People data.
- The same individual may have unrelated Person identifiers and profile information in different Academies.
- Cross-Academy information sharing requires an explicit integration and authorization process.
- Central statistics must not turn the central Academy User Directory into a global Person database.

## 6. Organizational Relationships

People may be associated with organizational structures within their Academy.

Examples include:

- Branch affiliation.
- Department affiliation.
- Organizational responsibilities.
- Internal staff relationships.

Requirements:

- Organizational relationships must be explicit.
- The People module must not own Tenant, Academy, or Branch registration.
- Organizational structure ownership remains with Tenancy or the relevant organizational module.
- People may reference organizational identifiers through defined contracts.
- Organizational association does not automatically grant permissions.
- Removing an organizational association must not automatically delete the Person record.

The exact ownership of staff employment, department assignments, and organizational membership records requires further domain analysis.

## 7. Business Participation

Person profiles may be referenced by other modules for business participation.

Examples include:

- Course enrollment.
- Career Path participation.
- Course Offering assignments.
- Attendance.
- Assessments.
- Consortium programs.
- Joint Program participation.

Requirements:

- The owning business module manages its participation records.
- People does not own enrollment or participation lifecycle.
- Removing a participant from a program must not automatically delete their Person record.
- Program participation must not automatically create general Tenant or Academy membership.
- A person participating in a Joint Program does not automatically gain unrestricted access to a provider Academy.
- Provider-owned records remain under provider authorization policies.

## 8. Personal Information

The People module must support controlled management of personal information.

Requirements:

- Only information required by approved business purposes should be collected.
- Access to personal information must be authorized.
- Sensitive profile fields must receive appropriate protection.
- Changes to important personal information must be auditable.
- Search results must respect field visibility and authorization policies.
- Personal information must not be copied to the Control Plane without an explicitly approved requirement.
- Retention, anonymization, and erasure must follow established legal and product policies.

Exact personal data fields and retention periods remain open decisions.

## 9. Person Lifecycle

The module must support:

- Person creation.
- Profile updates.
- Account association and disassociation.
- Student profile creation and updates.
- Instructor profile creation and updates.
- Person deactivation.
- Person archival.
- Authorized restoration where applicable.

Lifecycle operations must preserve historical business records.

A Person must not be physically deleted while doing so would violate applicable business, audit, or retention requirements.

## 10. Search and Retrieval

The module must support authorized retrieval and search of Academy-local People records.

Potential search fields include:

- Person name.
- Academy-local person number.
- Student number.
- Instructor number.
- Contact information where permitted.
- Profile status.
- Organizational association.

Search and listing operations must enforce authorization and avoid exposing records outside the caller's permitted scope.

## 11. Integration Contracts

Other modules may need to reference People records.

The People module must expose stable identifiers and explicit contracts for retrieving authorized profile information.

Business modules must not directly access People tables.

The People module must not own the lifecycle of records belonging to other modules.

## 12. Auditing

Security-relevant operations must be auditable, including:

- Person creation and archival.
- Changes to personal information.
- Student and Instructor Profile changes.
- Identity account association and disassociation.
- Changes to important organizational associations.

Audit records should identify the actor, affected Person, operation, Academy context, and timestamp.

## 13. Initial Implementation Direction

The People module will follow the Cohesio modular architecture.

Its internal structure will separate:

- Domain.
- Application.
- Infrastructure.
- Presentation.

The module owns its persistence and migrations within the Academy database.

The implementation must not depend on Academy.Identity persistence internals.

## 14. Dependencies

- Academy.Identity.
- Tenancy and organizational structure.
- Authorization foundation.
- Course Catalog and Learning.
- Enrollment and Offerings.
- Programs and Collaboration.
- Audit and integration infrastructure.

## 15. Open Decisions

- Exact Person profile fields.
- Whether Person numbers are mandatory and unique within an Academy.
- Whether student and instructor profiles are separate entities or specialized profile records.
- Staff employment and engagement ownership.
- Department and Branch affiliation lifecycle.
- Whether an Academy may create a Person before confirming their identity account.
- Account association and verification workflow.
- Duplicate Person detection and merging.
- Contact information verification.
- Personal data retention and anonymization.
- Emergency contacts and guardians.
- Bulk import and export requirements.
- Whether external organizations can provide verified Person information.

## 16. Acceptance Principles

1. Person records are Academy-local.
2. Identity accounts and Person profiles are separate concepts.
3. A Person may exist without an authentication account.
4. One Person may have multiple professional and educational profiles.
5. Participation records belong to their respective business modules.
6. Removing participation or organizational association does not automatically delete a Person.
7. Cross-Academy access is denied by default.
8. Personal information is protected through authorization and auditing.
9. No global Person identity is required.

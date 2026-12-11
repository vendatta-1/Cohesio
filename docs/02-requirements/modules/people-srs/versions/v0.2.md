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

---

# Version 0.2 — Identity and Profile Composition

## 1. Purpose of This Revision

This revision clarifies the boundaries between Person, Academy Account, specialized profiles, and IAM role assignments.

It also defines the expected registration, invitation, and account-linking behavior.

## 2. Domain Ownership

The People module owns:

- Person records.
- Core personal information.
- Contact information.
- StudentProfile.
- InstructorProfile.
- The association between a Person and an Academy account.
- Person lifecycle and profile lifecycle.

The Academy IAM module owns:

- Academy accounts.
- Authentication credentials.
- Account security.
- Account status.
- Roles and permissions.
- Role assignments.
- Invitations and their authentication-related lifecycle.
- Registration authorization policies.

Other business modules own their operational records.

Examples:

- Enrollment belongs to Offerings/Enrollment.
- Teaching assignments belong to Teaching.
- Attendance belongs to the relevant Teaching/Learning capability.
- Submissions and grades belong to Assessments.
- Career Path participation belongs to the relevant Programs/Offerings capabilities.

People must not become the owner of these records merely because they reference a Person.

## 3. Person

A Person represents an individual known to an Academy.

A Person:

- Belongs to exactly one Academy.
- Has a core personal record.
- May have zero or one linked Academy account.
- May have an optional StudentProfile.
- May have an optional InstructorProfile.
- May have both specialized profiles simultaneously.
- May exist without an Academy account.
- Must not exist without its core Person record.

Person identity is Academy-local.

The same human being may have separate Person records in different Academies. Cohesio must not automatically merge those records based on email, phone number, or name.

## 4. Academy Account Association

The People module maintains an optional one-to-one association between a Person and an Academy account.

The association references the Academy account identifier. It does not store credentials or authentication secrets.

Within one Academy:

- One Person can be linked to at most one Academy account.
- One Academy account can be linked to at most one Person.
- An account may exist before its Person association is established.
- A Person may exist before an account is created.
- Linking must be validated by trusted server-side workflows.
- A user must not be allowed to link an arbitrary account to their Person record.

The association must not cross Academy boundaries.

The account's login identifier is not the Person's contact email. They are separate concepts and may differ.

## 5. Specialized Profiles

### 5.1 StudentProfile

StudentProfile contains information specific to a person's student experience.

It is optional.

Its existence does not imply:

- An active Student role assignment.
- Enrollment in a course or Career Path.
- An active subscription.
- A financial obligation.
- Access to learning resources.

These conditions belong to IAM and the relevant business modules.

### 5.2 InstructorProfile

InstructorProfile contains information specific to a person's instructor experience.

It is optional.

It may contain professional information such as:

- Biography.
- Qualifications.
- Professional experience.
- Areas of expertise.
- Relevant professional credentials.

Its existence does not imply:

- An active Instructor role assignment.
- An active teaching assignment.
- Permission to access every course or branch.

Teaching authorization and assignments belong to their respective modules.

### 5.3 Profile Coexistence

A Person may have:

- Neither specialized profile.
- StudentProfile only.
- InstructorProfile only.
- Both StudentProfile and InstructorProfile.

Creating or removing one specialized profile must not automatically create or remove the other.

Removing a specialized profile must not delete historical business records.

## 6. Role and Profile Separation

Profiles describe a person's relationship with the Academy.

Role assignments define authorized responsibilities.

The People module must not create, modify, or revoke IAM role assignments directly.

Workflows that require both profile and role changes must coordinate through explicit application contracts or domain integration.

An existing Student role assignment must not be removed simply because an Instructor role is added.

Student and Instructor experiences may coexist when the Academy's authorization policy permits both.

## 7. Student Registration

Academies may enable public student registration according to their registration policies.

The expected workflow is:

1. The person submits the registration information.
2. Academy IAM validates the registration policy.
3. Academy IAM creates the Academy account.
4. Academy IAM assigns the Student role when authorized by the registration policy.
5. People creates the Person record and StudentProfile, or completes an existing eligible Person record.
6. People establishes the account association.
7. The account becomes available according to the applicable activation and verification rules.

Registration must not allow the client to select privileged roles.

A public registration response must not disclose whether an email address already belongs to an account.

## 8. Instructor Invitation

Instructor access is granted through an authorized invitation workflow.

The expected workflow is:

1. An authorized administrator requests an instructor invitation.
2. IAM validates the administrator's delegation authority and Academy scope.
3. The system checks for an existing account within that Academy without exposing account existence through an unauthorized public response.
4. If an eligible account exists, the invitation can be associated with that account after the required verification.
5. Otherwise, the invitation flow creates or activates a new Academy account after acceptance.
6. IAM assigns the Instructor role according to the authorized invitation workflow.
7. People creates or completes the Person and InstructorProfile.
8. The account association is established or reused.

An existing Student must not receive a duplicate account merely because they are invited to become an Instructor.

Adding the Instructor responsibility must not automatically remove the Student responsibility.

## 9. Existing Person and Account Reuse

When an existing Academy student becomes an instructor:

- The existing Academy account is reused.
- The existing Person record is reused.
- The existing StudentProfile is preserved.
- InstructorProfile is created or completed.
- The Instructor role is assigned independently by IAM.
- Existing enrollment, financial, attendance, learning, and assessment records remain intact.

The same principles apply when an Instructor becomes a Student.

## 10. Academy Isolation

People records and profile information belong to one Academy.

Two Academies may independently contain:

- The same person's name.
- The same contact email.
- The same phone number.
- Separate Person identifiers.
- Separate Academy accounts.
- Different profiles and account states.

No global person matching or automatic cross-Academy account linking is permitted in the initial design.

Cross-Academy identity resolution requires a separately approved privacy and security design.

## 11. Data and Privacy Requirements

- Login identifiers and contact information must be modeled separately.
- Public registration must not reveal account existence.
- Personal data must be accessible only to authorized users and purposes.
- Sensitive authentication data must never be stored in People.
- Profile visibility must not grant authorization.
- Changes to personal data and profile lifecycle must be auditable where appropriate.
- The system must minimize unnecessary duplication of personal data within an Academy.

## 12. Acceptance Criteria

1. A Person can exist without an Academy account.
2. An Academy account can exist before its Person association is established.
3. A Person can have both StudentProfile and InstructorProfile.
4. One Person cannot be linked to two Academy accounts in the same Academy.
5. One Academy account cannot be linked to two Person records.
6. A student becoming an instructor reuses the existing account and Person.
7. Adding an Instructor role does not automatically revoke the Student role.
8. Profile creation does not automatically create a role assignment.
9. Profile deletion does not delete historical business records.
10. Person and account associations cannot cross Academy boundaries.
11. People does not own authentication credentials or role assignments.
12. Public registration does not disclose whether an account already exists.

## 13. Out of Scope

The following are not defined by this specification:

- Exact database schema and table structure.
- Global identity matching across Academies.
- Cross-Academy person merging.
- Complete enrollment and teaching workflows.
- Financial account and subscription logic.
- Detailed document verification and accreditation workflows.
- Final personal-data retention and erasure policy.

These concerns require their respective module specifications or dedicated architecture decisions.

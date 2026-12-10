# Cohesio — Software Requirements Specification

| Attribute | Value |
|---|---|
| Document ID | COH-SRS-000 |
| Version | 0.1 |
| Status | Draft |
| Product | Cohesio |
| Date | 2026-12-11 |

# 1. Introduction

## 1.1 Purpose

This document defines the functional and non-functional requirements
for Cohesio.

It is the primary requirements reference for product development,
architecture, implementation, and verification.

## 1.2 Product Description

Cohesio is a multi-tenant, white-label educational platform that
enables independent educational organizations to manage their
academic operations and collaborate through structured educational
programs.

The platform supports both independent institutional learning
and cross-organizational learning experiences.

## 1.3 Product Goals

- Enable independent educational organizations to operate on one platform.
- Maintain strict ownership and isolation between organizations.
- Support academies and branches within organizational hierarchies.
- Provide global identities with contextual organizational memberships.
- Support courses, career paths, and structured learning offerings.
- Enable controlled collaboration between independent organizations.
- Support joint educational programs without merging participating tenants.
- Provide configurable white-label experiences.

## 1.4 Terminology

| Term | Definition |
|---|---|
| Platform | The complete Cohesio SaaS system |
| Tenant | An independent customer organization and primary isolation boundary |
| Academy | An educational organization operating within a Tenant |
| Branch | A physical or operational subdivision of an Academy |
| User | A global authenticated identity |
| Membership | A user's affiliation with an organization |
| Course | An independently owned educational definition |
| Course Version | A revision of a course's educational content |
| Course Offering | A scheduled delivery of a course |
| Career Path | A structured learning journey composed of requirements |
| Consortium | A formal collaboration between independent Tenants |
| Joint Program | An educational program governed by a Consortium |
| Program Component | An educational component delivered by a participating organization |

# 2. Stakeholders and Actors

## 2.1 Platform-Level Actors

- Platform Super Administrator
- Platform Operations Administrator
- Platform Support Agent

## 2.2 Organization-Level Actors

- Tenant Owner
- Tenant Administrator
- Academy Administrator
- Branch Manager
- Instructor
- Student

## 2.3 Collaboration-Level Actors

- Consortium Administrator
- Consortium Member Representative
- Joint Program Administrator
- Joint Program Coordinator
- Joint Program Participant

These are business actor categories, not global User roles.
Authorization is contextual and must be explicitly assigned.

# 3. Organizational Model

## 3.1 Tenant

A Tenant represents an independent customer organization.

Each Tenant owns its organizational configuration, academies,
memberships, and resources assigned to it.

A Tenant is the primary customer-level security and isolation boundary.

## 3.2 Academy

An Academy belongs to one Tenant.

An Academy manages its educational identity, academic resources,
and operational activities within the permissions granted by its Tenant.

Each Academy can have its own verified domain or subdomain.

## 3.3 Branch

A Branch belongs to an Academy.

It represents a subdivision of that Academy and can be used for
scoped administration and academic operations.

## 3.4 Organizational Ownership

Resources must have explicit ownership.

A user affiliation does not automatically grant access to every
resource belonging to the affiliated organization.

# 4. Identity and Access Requirements

## 4.1 Global Identity

IAM-FR-001: The system shall maintain a global identity for each user.

IAM-FR-002: A user shall be able to hold memberships in multiple
organizations when explicitly invited or admitted.

IAM-FR-003: A user's global identity shall be independent of
organizational memberships.

IAM-FR-004: Removing an organizational membership shall not
automatically delete the global user identity.

## 4.2 Memberships

IAM-FR-005: The system shall maintain explicit organizational
membership records.

IAM-FR-006: Memberships shall have lifecycle states.

IAM-FR-007: Membership authorization shall be scoped to the
relevant organization and permitted resources.

IAM-FR-008: The system shall support roles and permissions
at appropriate organizational scopes.

IAM-FR-009: Program participation shall not automatically create
a general Tenant membership.

## 4.3 Authentication and Authorization

IAM-FR-010: The system shall authenticate global user identities.

IAM-FR-011: The system shall evaluate authorization server-side.

IAM-FR-012: Tenant and Academy context shall never be trusted
solely because a client supplied an identifier.

IAM-FR-013: Platform, organizational, and program permissions
shall remain distinct authorization contexts.

# 5. White-Label and Domain Requirements

WL-FR-001: An Academy shall be configurable with an independently
verified domain or subdomain.

WL-FR-002: The platform shall support custom domains.

WL-FR-003: The platform shall resolve the organizational context
from a verified hostname.

WL-FR-004: Domain resolution shall identify context but shall not
grant authorization.

WL-FR-005: A user shall be authenticated globally and authorized
independently within the resolved organizational context.

WL-FR-006: The platform shall support a separate platform
administration domain.

WL-FR-007: Academy experiences shall be independently branded
according to their configuration.

# 6. Academic Catalog Requirements

## 6.1 Courses

CAT-FR-001: A Course shall belong to exactly one owning Academy.

CAT-FR-002: Two Academies may independently create courses with
the same title.

CAT-FR-003: Identical course titles shall not imply shared ownership
or shared course identity.

CAT-FR-004: Course ownership shall control who can modify and publish
the course definition.

CAT-FR-005: The system shall support course versions.

CAT-FR-006: Published course versions shall be immutable.

CAT-FR-007: Changes to published course content shall create
a new version.

## 6.2 Curriculum

CAT-FR-008: A course shall support structured curriculum content.

CAT-FR-009: Curriculum may contain sections, lessons, and
learning materials.

CAT-FR-010: Access to course content shall be evaluated according
to ownership and explicit permissions.

# 7. Course Delivery and Enrollment

ENR-FR-001: The system shall support Course Offerings.

ENR-FR-002: A Course Offering shall reference an appropriate
published Course Version.

ENR-FR-003: A Course Offering shall support scheduling and
delivery configuration.

ENR-FR-004: The system shall support learner enrollment.

ENR-FR-005: The system shall support instructor assignment.

ENR-FR-006: Enrollment and participation shall be represented
independently of global user identity.

ENR-FR-007: The system shall enforce eligibility and enrollment
authorization rules.

# 8. Career Paths

CP-FR-001: The system shall support Career Paths composed of
structured course requirements.

CP-FR-002: Career Paths shall support versioning.

CP-FR-003: Published Career Path versions shall be immutable.

CP-FR-004: A Career Path version shall define its required
courses and completion conditions.

CP-FR-005: A Career Path Offering shall deliver a specific
Career Path version.

CP-FR-006: Participation shall preserve the version against
which the learner enrolled.

CP-FR-007: A Career Path requirement shall reference an explicit
Course and Course Version.

CP-FR-008: The owning Academy shall authorize the use of its
course within another Academy's Career Path.

# 9. Consortium and Joint Programs

## 9.1 Consortium

COL-FR-001: The system shall support Consortia connecting
independent Tenants.

COL-FR-002: Consortium membership shall explicitly record
participating Tenants.

COL-FR-003: Consortium membership shall not merge participating
Tenants or their data.

COL-FR-004: A Consortium may designate a Lead Organization.

COL-FR-005: Lead Organization status shall not automatically
grant unrestricted access to participating organizations.

## 9.2 Joint Programs

COL-FR-006: A Joint Program shall be governed by a Consortium.

COL-FR-007: A Joint Program shall contain Program Components.

COL-FR-008: Each Program Component shall identify its provider
and the relevant Course Offering.

COL-FR-009: A provider shall retain control over its own courses,
instructors, assessments, and grades.

COL-FR-010: Cross-organization access shall be explicitly authorized,
limited in scope, and auditable.

COL-FR-011: Aggregated learner progress and completion data
shall only be shared when explicitly authorized.

COL-FR-012: Program roles shall be contextual rather than
global user roles.

## 9.3 Admission

COL-FR-013: An individual may independently apply to a Joint Program.

COL-FR-014: An authorized participating Academy shall approve
an application unless a separately approved delegation model
is introduced.

COL-FR-015: An Academy may nominate one of its affiliated learners.

COL-FR-016: An individual organizer shall not personally invite
an unaffiliated learner into a program.

COL-FR-017: The system shall distinguish applications,
nominations, admission decisions, and program enrollment.

COL-FR-018: Program enrollment shall not automatically create
a Tenant membership.

## 9.4 Visibility

COL-FR-019: Consortium visibility shall support Private,
Discoverable, and Public modes.

COL-FR-020: Organization membership visibility shall support
Private, JointProgramParticipantsOnly, ConsortiumMembers,
and Public modes.

COL-FR-021: Joint Program visibility shall be independent
of Consortium visibility.

COL-FR-022: Visibility configuration shall not grant authorization.

COL-FR-023: Governance administrators shall only access
information necessary for their administrative responsibilities.

COL-FR-024: Information disclosure shall be limited to its
authorized operational purpose.

# 10. Teaching and Learning

LRN-FR-001: The system shall support learning progress tracking.

LRN-FR-002: The system shall support learning materials.

LRN-FR-003: The system shall support assignments.

LRN-FR-004: The system shall support learner submissions.

LRN-FR-005: The system shall support assessments.

LRN-FR-006: The system shall support grading.

LRN-FR-007: The system shall preserve the ownership of assessments
and grades by the responsible Academy.

LRN-FR-008: The system shall support attendance records.

# 11. Non-Functional Requirements

## 11.1 Security

NFR-SEC-001: Tenant isolation shall be enforced on every relevant
data access path.

NFR-SEC-002: Authorization shall be enforced server-side.

NFR-SEC-003: Privileged operations shall be auditable.

NFR-SEC-004: Cross-tenant access shall require explicit authorization.

NFR-SEC-005: Sensitive credentials and tokens shall never be
stored in plaintext.

## 11.2 Architecture

NFR-ARC-001: The initial system shall follow a Modular Monolith
architecture.

NFR-ARC-002: Each module shall own its internal domain model.

NFR-ARC-003: Modules shall communicate through explicit contracts.

NFR-ARC-004: Cross-module dependencies shall remain controlled
and acyclic.

NFR-ARC-005: Each HTTP-enabled module shall own its Presentation
project.

NFR-ARC-006: The initial system shall use one composed API Host.

## 11.3 Maintainability

NFR-MNT-001: Business rules shall be testable independently
of infrastructure.

NFR-MNT-002: Architecture boundaries shall be verified
through automated tests.

NFR-MNT-003: Significant architectural decisions shall be documented.

NFR-MNT-004: Requirements shall be traceable to implementation
and tests.

## 11.4 Reliability and Observability

NFR-REL-001: Critical business operations shall preserve
transactional consistency.

NFR-OBS-001: The platform shall support structured application logging.

NFR-OBS-002: Requests shall support correlation identifiers.

NFR-OBS-003: Critical administrative and security operations
shall produce auditable records.

# 12. Initial Release Boundaries

The initial release prioritizes:

- Tenant, Academy, and Branch management.
- Identity and access management.
- People and memberships.
- Academic catalog and course versions.
- Course offerings and enrollment.
- Teaching and scheduling.
- Learning materials and progress.
- Assignments and basic assessments.
- Career Path foundations.
- Consortium and Joint Program foundations.

Advanced analytics, billing, marketplace, integrated conferencing,
advanced realtime communication, and AI capabilities are deferred.

# 13. Open Requirements

The following areas require detailed analysis before their
respective module specifications can be approved:

- Detailed Tenant and Academy lifecycle.
- Domain verification and domain conflict handling.
- Membership invitation and suspension lifecycle.
- Permission inheritance and scope resolution.
- Course publication and retirement lifecycle.
- Enrollment capacity, cancellation, and transfer rules.
- Career Path completion and equivalency rules.
- Consortium governance and voting.
- Joint Program application and admission workflows.
- Cross-organization data disclosure.
- Assessment attempts, grading policies, and appeals.
- Data retention, privacy, and export.
- Availability, performance, scalability, and recovery targets.

# 14. Requirements Governance

This document is Draft v0.1.

Requirements become binding only after review and approval.

Changes must preserve requirement identifiers where possible,
record their rationale, and update the change history.

Each module will receive a detailed module-level SRS derived
from this Master SRS.

# Catalog & Curriculum SRS — Changelog

## Version 0.1

**Status:** Initial Draft

### Added
- Defined the Catalog & Curriculum bounded context.
- Established Academy-local Course ownership.
- Distinguished Course from CourseOffering.
- Defined CourseVersion and published-version immutability.
- Defined Academy-local categories and subject classifications.
- Defined learning outcomes and curriculum hierarchy.
- Defined sections, lessons, and structured content blocks.
- Established course publication and archival requirements.
- Defined catalog visibility and discovery requirements.
- Established Academy IAM and trusted Academy context requirements.
- Defined integration boundaries with Tenancy, People, Files, Offerings, and Learning.
- Added data consistency, security, reliability, and observability requirements.
- Added domain, application, infrastructure, integration, security, and architecture testing requirements.
- Recorded initial design assumptions and open decisions.

### Design Constraints
- A Course belongs to exactly one Academy.
- A published CourseVersion is immutable.
- A CourseOffering references an exact published CourseVersion.
- Publishing a new version does not silently modify existing offerings.
- Catalog does not own enrollment, teaching assignments, learner progress, assessments, or physical file storage.
- Catalog visibility does not grant authorization.
- Cross-Academy access is denied by default.


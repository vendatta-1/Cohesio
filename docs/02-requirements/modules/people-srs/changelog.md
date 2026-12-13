# People SRS Changelog

## v0.2 — 2026-12-11

**Status:** Draft

### Added

- Explicit separation between Person and Academy IAM account.
- Optional one-to-one Person–Account association.
- Support for Person records without accounts.
- Support for Academy accounts before Person completion.
- Optional StudentProfile and InstructorProfile composition.
- Support for simultaneous Student and Instructor profiles.
- Student self-registration workflow.
- Authorized Instructor invitation workflow.
- Existing student-to-instructor transition workflow.
- Explicit module ownership boundaries.
- Personal contact information versus authentication identifier distinction.
- Cross-module reliability and integration requirements.
- Acceptance criteria and open design questions.

### Clarified

- IAM owns roles, permissions, and role assignments.
- People owns Person and specialized personal profiles.
- Profile existence does not imply academic participation.
- Role changes must not destroy historical academic records.
- Academy identities remain isolated.

### Preserved

- Version 0.1 remains an immutable historical snapshot.

# Academy IAM SRS — Changelog

## Version 0.1

**Status:** Initial Draft

### Added

- Academy-local identity and authentication requirements.
- Independent Academy Identity persistence.
- Academy account and membership lifecycle.
- Scoped role-based authorization.
- Academy, Branch, and Resource scopes.
- Student self-registration requirements.
- Instructor invitation and onboarding requirements.
- Multiple concurrent roles for one account.
- People integration and account association requirements.
- Academy administration and delegation requirements.
- Security, audit, privacy, and integration requirements.
- Initial acceptance criteria and open decisions.

### Architectural Constraints

- Academy IAM is independent from Platform IAM and Tenant Administration IAM.
- ASP.NET Core Identity is the selected identity technology.
- Each Academy owns its own credentials, accounts, memberships, and authorization state.
- People owns Person and specialized profiles.
- Academy IAM owns authentication and authorization.
- Student and Instructor roles may coexist.
- Instructor onboarding requires authorized administrative action.
- No cross-Academy authentication or implicit authorization is permitted.

### Notes

This is the initial requirements baseline. Open decisions must be resolved before the corresponding implementation work makes them permanent.

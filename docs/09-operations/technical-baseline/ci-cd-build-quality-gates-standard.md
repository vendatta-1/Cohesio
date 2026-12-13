# CI/CD Build and Quality Gates Standard

**Status:** Accepted baseline

## 1. Purpose

Define the automated quality gates required before Cohesio changes can be merged.

## 2. CI platform

Use GitHub Actions for repository CI.

Workflows must be version-controlled in `.github/workflows`.

## 3. Pull request pipeline

A pull request must run the following gates:

1. Checkout source.
2. Install the SDK selected by `global.json`.
3. Restore dependencies.
4. Verify formatting.
5. Build the solution.
6. Run analyzers and compiler checks.
7. Run unit tests.
8. Run architecture tests.
9. Run integration tests requiring PostgreSQL.
10. Collect test results and relevant coverage.
11. Perform dependency vulnerability checks.
12. Perform secret scanning where configured.

The pipeline must fail when a required gate fails.

## 4. Build rules

Use deterministic build settings where practical.

Nullable warnings and configured analyzers must be enforced.

Do not suppress compiler or analyzer warnings broadly to make CI pass.

## 5. Formatting

Use `dotnet format` or the repository-approved equivalent.

Formatting verification must not silently modify source during CI.

Developers should run formatting locally before submitting a pull request.

## 6. Database integration CI

Use PostgreSQL 18 through a service container or Testcontainers.

CI must validate migrations and persistence behavior against PostgreSQL.

Do not replace PostgreSQL integration tests with EF Core InMemory tests.

## 7. Dependency security

Run dependency vulnerability checks.

Review:
- Direct dependencies.
- Transitive dependencies.
- Known vulnerabilities.
- License changes.
- Deprecated packages.
- Package source and provenance where practical.

A security exception must be documented with owner, rationale and expiry/review date.

## 8. Secret scanning

Prevent accidental commits of:
- Database credentials.
- OAuth secrets.
- Signing keys.
- API tokens.
- Private keys.
- Production configuration.

If a secret is committed, removing it from the latest commit is not sufficient. Revoke or rotate the exposed credential.

## 9. Branch and pull request rules

Protect the main branch.

Require:
- Pull request review.
- Successful required CI checks.
- No unresolved merge conflicts.
- Reviewed migration changes.
- Documented architecture decisions for significant design changes.

Do not commit directly to the protected main branch as the normal workflow.

## 10. Build artifacts

CI may produce:
- Test result artifacts.
- Coverage reports.
- Published application artifacts.
- Container images.
- SBOM artifacts.

Artifacts must be associated with a commit SHA and build run.

## 11. Container build

Build container images after the required quality gates pass.

Use supported runtime images.

Scan images for known vulnerabilities.

Tag images with immutable commit identifiers in addition to any human-readable release tags.

Do not embed secrets in image layers.

## 12. Deployment policy

Production deployment is not defined by this baseline.

Before production deployment is introduced, define:
- Environments.
- Approval requirements.
- Secret injection.
- Database migration execution.
- Deployment strategy.
- Health verification.
- Rollback strategy.
- Backup and restore requirements.
- Incident response ownership.

Do not automatically deploy to production merely because a pull request merges.

## 13. Migration deployment

Database migrations must be reviewed and executed through a controlled deployment step.

Destructive migrations require:
- Backup or recovery strategy.
- Data migration plan.
- Compatibility analysis.
- Rollback or forward-fix plan.
- Explicit approval.

## 14. Release readiness

A release candidate must have:
- Passing required CI.
- Reviewed dependencies.
- No unresolved critical security issue.
- Reviewed database migrations.
- Updated operational documentation.
- Known configuration requirements.
- A tested recovery strategy appropriate to the change.

## 15. Future enhancements

Potential future additions:
- Staging deployment automation.
- Production approval workflows.
- Automated container signing.
- SBOM policy enforcement.
- Deployment provenance.
- Dynamic application security testing.
- OWASP ZAP API security scanning.
- Scheduled dependency and image scanning.

These must be introduced according to operational maturity, not merely added as unused pipeline steps.

## 16. Related standards

- Runtime, Framework and Language Standard
- Dependency and Package Management Standard
- Docker Development Environment Standard
- Testing Infrastructure and Quality Standard
- API Authentication and Security Standard

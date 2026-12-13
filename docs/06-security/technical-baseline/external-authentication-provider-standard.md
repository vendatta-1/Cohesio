# External Authentication Provider Standard

**Status:** Accepted design  
**Initial providers:** Google and GitHub

## 1. Purpose

Define how Cohesio integrates external authentication providers without delegating Cohesio identity, authorization or account ownership to third parties.

## 2. Core principle

External providers authenticate an external account.

Cohesio owns:
- The Cohesio user.
- Identity context.
- Tenant and Academy memberships.
- Role assignments.
- Permissions.
- Account lifecycle.
- Cohesio sessions and tokens.
- Security audit history.

A successful Google or GitHub login does not automatically create an Academy membership, Tenant role or Platform privilege.

## 3. Provider responsibilities

### Google

Google is an OpenID Connect-compatible identity provider.

Use the stable OIDC subject (`sub`) as the external provider identifier.

Do not use email as the stable external identity key.

### GitHub

GitHub provides OAuth authentication.

Use the stable GitHub account identifier returned by the provider.

Email may be private, missing or change over time. It must not be the stable provider key.

## 4. Provider registration

Each environment must have separately registered OAuth/OIDC applications where practical.

Maintain separate registrations for:
- Local development.
- Staging.
- Production.

Each registration must define:
- Client identifier.
- Authorized callback URI.
- Allowed origins where applicable.
- Approved scopes.
- Secret storage location.
- Responsible operational owner.

Production callback URIs must use HTTPS.

Never commit provider client secrets.

## 5. Callback handling

The authentication flow must:
1. Start from a Cohesio-controlled endpoint.
2. Generate and validate state.
3. Use the framework-supported correlation mechanism.
4. Use nonce validation for OIDC flows where applicable.
5. Validate the callback URI and provider response.
6. Exchange authorization codes through the supported handler.
7. Resolve the external provider subject.
8. Resolve the associated Cohesio user or begin a safe onboarding workflow.
9. Issue Cohesio's own authentication/session result.

Do not accept arbitrary callback URLs or arbitrary post-login redirect destinations.

## 6. External login persistence

Use ASP.NET Core Identity's external login association model or an equivalent module-owned abstraction.

The logical uniqueness key is:

`(ProviderName, ProviderSubject)`

The association points to one Cohesio user in the appropriate identity store.

Provider names must be normalized consistently.

A provider subject must be treated as opaque and case-sensitive unless the provider's documented contract states otherwise.

## 7. Account creation

An external login may begin a registration workflow.

It must not bypass Cohesio's registration policy.

Before account activation:
- Validate the provider identity.
- Collect any required Cohesio profile information.
- Apply the correct identity-context onboarding policy.
- Confirm any required email ownership.
- Apply terms and privacy acceptance where required.
- Create no privileged role by default.

Academy membership must still be established through the Academy's approved invitation, registration or administrative workflow.

## 8. Account linking

Linking requires:
- An authenticated Cohesio account.
- Recent reauthentication where appropriate.
- A fresh provider challenge.
- Valid callback state and correlation.
- A provider subject not already linked to another user.
- An explicit confirmation step.

Matching email addresses alone are insufficient for automatic linking.

If an external account is already linked elsewhere, reject the operation and provide a safe recovery path.

Unlinking requires confirmation and must not leave the user without a usable authentication method.

## 9. Provider token handling

Provider access tokens are not Cohesio API tokens.

Do not persist provider tokens unless a separately approved integration feature requires them.

If persistence is required:
- Encrypt at rest.
- Restrict access.
- Record purpose and granted scopes.
- Track expiry.
- Define revocation behavior.
- Never log token values.

## 10. Identity context handling

A provider login must resolve the Cohesio identity context through server-side account and membership data.

The client may request a context selection, but the server must validate that the authenticated user is entitled to use it.

A provider callback must never directly establish:
- Platform operator status.
- Tenant administrator status.
- Academy administrator status.
- Instructor status.
- Student enrollment.

Those are Cohesio-owned authorization and business decisions.

## 11. Provider failure

If Google or GitHub is unavailable:
- Local login remains available where enabled.
- Existing Cohesio sessions follow their own expiry and revocation policy.
- Account recovery must not depend exclusively on the unavailable provider.
- Provider errors must not leak secrets or internal callback data.
- Retry behavior must not create duplicate accounts or associations.

## 12. User experience

The login interface may display:
- Continue with Google.
- Continue with GitHub.
- Local sign-in where enabled.

The interface must not imply that signing in with a provider automatically grants access to an Academy.

Users must be able to inspect and manage linked providers through account security settings.

## 13. Audit events

Record:
- External login started where appropriate.
- External login succeeded.
- External login failed according to security policy.
- Provider association created.
- Provider association removed.
- Provider association conflict.
- Account recovery triggered by provider unavailability.

Never record authorization codes or provider tokens.

## 14. Tests

Test:
- Valid and invalid callbacks.
- State mismatch.
- Correlation failure.
- Invalid OIDC nonce.
- Provider subject mismatch.
- Missing or private email.
- Duplicate external identity.
- Explicit account linking.
- Unlinking final sign-in method.
- Provider outage.
- Cross-context access denial.
- No automatic role or membership assignment.

## 15. Related standards

- API Authentication and Security Standard
- Platform IAM Security Model
- Authorization Model
- Account Lifecycle Application Workflows

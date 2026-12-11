# Payment Provider Integration Architecture

| Property | Value |
|---|---|
| Document ID | COH-ARCH-SUB-002 |
| Status | Proposed |
| Version | 0.1 |
| Date | 2026-12-11 |

## 1. Purpose

This document defines the architectural boundary between the
Subscription and Billing domain and external payment providers.

The core domain must remain independent of provider-specific
SDKs, protocols, and data models.

## 2. Architectural Principle

Payment providers are external infrastructure.

Subscription and Billing owns the commercial meaning of payment
outcomes.

A provider reports transaction outcomes; it does not decide
Cohesio subscription lifecycle or organizational availability.

## 3. Logical Components

### Subscription Application

Coordinates payment use cases and validates business rules.

### Payment Provider Abstraction

Defines provider-independent operations for:

- Creating a payment request.
- Retrieving a payment outcome.
- Requesting a refund.
- Retrieving a refund outcome.
- Validating provider notifications.

### Provider Adapter

Translates provider-specific requests, responses, and notifications
into internal contracts.

### Payment Persistence

Stores internal payment attempts, provider references, validated
outcomes, and reconciliation state.

### Notification Endpoint

Receives provider notifications through the module's Presentation
boundary.

### Reconciliation Worker

Checks uncertain or inconsistent payment outcomes against
the provider's authoritative transaction state.

## 4. Payment Initiation

The application:

1. Authorizes the operation.
2. Validates the Tenant and Subscription context.
3. Identifies the billing obligation.
4. Creates an internal Payment attempt.
5. Requests payment through the provider abstraction.
6. Persists the provider reference and current outcome.
7. Returns an appropriate payment initiation result.

A payment request being accepted by the provider does not mean
the payment succeeded.

## 5. Provider Notifications

Provider notifications must:

- Use authenticated transport or signature validation.
- Be validated against the expected provider.
- Be correlated to an existing internal Payment.
- Be checked for duplicate delivery.
- Be checked for valid state transitions.
- Be persisted before downstream commercial effects are applied.

Notifications must not directly update Tenant or Academy records.

## 6. Idempotency

Payment initiation must support idempotency keys.

Provider notification processing must maintain unique notification
or transaction identities where available.

Repeated notifications must not:

- Create duplicate Payment records.
- Allocate the same payment twice.
- Extend a SubscriptionPeriod twice.
- Trigger duplicate refunds.
- Publish duplicate business effects.

## 7. Out-of-Order and Uncertain Outcomes

A delayed or out-of-order notification must not blindly overwrite
a confirmed payment outcome.

If the provider outcome is uncertain, the application must reconcile
against the provider's authoritative transaction state.

The system must preserve the history of received notifications
and reconciliation decisions.

## 8. Refunds

Refund operations must reference an existing confirmed Payment.

The provider adapter performs provider-specific refund requests.

Subscription and Billing validates the refundable amount and
records the internal Refund lifecycle.

A successful refund does not automatically cancel a Subscription.

## 9. Security

- Provider credentials must be held in protected configuration
  or secret management.
- Secrets must not appear in logs or application responses.
- Notification authenticity must be verified.
- Replay protection must be implemented.
- Payment card data must not be stored unless a separately approved
  compliant architecture explicitly requires it.
- Provider references must not be treated as authorization tokens.

## 10. Failure Handling

The integration must tolerate:

- Provider timeouts.
- Duplicate notifications.
- Delayed notifications.
- Provider downtime.
- Uncertain transaction outcomes.
- Failed refund requests.
- Temporary persistence or publication failures.

Retry policies must distinguish safe retryable operations from
operations requiring provider reconciliation.

## 11. Observability

Record structured operational information including:

- Internal PaymentId.
- Provider identifier.
- Provider reference where safe.
- CorrelationId.
- Operation type.
- Outcome.
- Retry count.
- Failure classification.

Never log provider credentials, card security codes, or sensitive
payment authentication data.

## 12. Provider Independence

The domain and application layers must not depend on provider
SDK types.

Provider-specific contracts must remain inside infrastructure
adapters.

The provider selection and implementation details remain open
until commercial requirements are finalized.

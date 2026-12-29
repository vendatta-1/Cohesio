using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Accounts.Events;

public sealed record TenantAccountActivated(
    TenantAccountId AccountId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantAccountDomainEvent(AccountId, Actor, OccurredOnUtc);

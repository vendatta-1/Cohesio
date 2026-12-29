using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Accounts.Events;

public sealed record TenantAccountSuspended(
    TenantAccountId AccountId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantAccountDomainEvent(AccountId, Actor, OccurredOnUtc);

using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Accounts.Events;

public sealed record AcademyAccountCreated(
    AcademyAccountId AccountId,
    Guid AcademyId,
    AcademyIdentityUserId IdentityUserId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyAccountDomainEvent(AccountId, AcademyId, Actor, OccurredOnUtc);

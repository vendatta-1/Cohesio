using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Accounts.Events;

public sealed record AcademyAccountDeactivated(
    AcademyAccountId AccountId,
    Guid AcademyId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyAccountDomainEvent(AccountId, AcademyId, Actor, OccurredOnUtc);

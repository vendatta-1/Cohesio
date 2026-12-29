using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Domain.Academy.Memberships.Events;

public sealed record AcademyMembershipSuspended(
    AcademyMembershipId MembershipId,
    Guid AcademyId,
    AcademyAccountId AccountId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyMembershipDomainEvent(MembershipId, AcademyId, AccountId, Actor, OccurredOnUtc);

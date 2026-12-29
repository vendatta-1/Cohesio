using System;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Memberships;

/// <summary>Read-model DTO representing an <see cref="AcademyMembership"/>.</summary>
public sealed record AcademyMembershipDto(
    Guid Id,
    Guid AcademyId,
    Guid AcademyAccountId,
    AcademyMembershipStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? JoinedAtUtc,
    DateTimeOffset? SuspendedAtUtc,
    DateTimeOffset? RevokedAtUtc)
{
    /// <summary>Maps an <see cref="AcademyMembership"/> domain entity to its presentation DTO.</summary>
    public static AcademyMembershipDto FromEntity(AcademyMembership entity) =>
        new(
            entity.Id.Value,
            entity.AcademyId,
            entity.AcademyAccountId.Value,
            entity.Status,
            entity.CreatedAtUtc,
            entity.JoinedAtUtc,
            entity.SuspendedAtUtc,
            entity.RevokedAtUtc);
}

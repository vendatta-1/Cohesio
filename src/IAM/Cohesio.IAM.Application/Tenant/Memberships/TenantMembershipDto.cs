using System;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Memberships;

public sealed record TenantMembershipDto(
    Guid Id,
    Guid TenantAccountId,
    Guid TenantId,
    TenantMembershipStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? JoinedAtUtc,
    DateTimeOffset? SuspendedAtUtc,
    DateTimeOffset? RevokedAtUtc)
{
    public static TenantMembershipDto FromEntity(TenantMembership entity) =>
        new(
            entity.Id.Value,
            entity.TenantAccountId.Value,
            entity.TenantId,
            entity.Status,
            entity.CreatedAtUtc,
            entity.JoinedAtUtc,
            entity.SuspendedAtUtc,
            entity.RevokedAtUtc);
}

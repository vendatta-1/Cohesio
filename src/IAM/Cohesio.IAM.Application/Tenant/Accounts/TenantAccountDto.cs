using System;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Application.Tenant.Accounts;

public sealed record TenantAccountDto(
    Guid Id,
    Guid IdentityUserId,
    string DisplayName,
    string ContactEmail,
    TenantAccountStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ActivatedAtUtc,
    DateTimeOffset? SuspendedAtUtc,
    DateTimeOffset? DeactivatedAtUtc,
    long SecurityVersion)
{
    public static TenantAccountDto FromEntity(TenantAccount entity) =>
        new(
            entity.Id.Value,
            entity.IdentityUserId.Value,
            entity.DisplayName,
            entity.ContactEmail,
            entity.Status,
            entity.CreatedAtUtc,
            entity.ActivatedAtUtc,
            entity.SuspendedAtUtc,
            entity.DeactivatedAtUtc,
            entity.SecurityVersion);
}

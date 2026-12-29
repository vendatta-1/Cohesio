using System;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Operators;

public sealed record PlatformOperatorDto(
    Guid Id,
    Guid IdentityUserId,
    string DisplayName,
    PlatformOperatorStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ActivatedAtUtc,
    DateTimeOffset? SuspendedAtUtc,
    DateTimeOffset? DeactivatedAtUtc,
    long SecurityVersion)
{
    public static PlatformOperatorDto FromEntity(PlatformOperator entity) =>
        new(
            entity.Id.Value,
            entity.IdentityUserId.Value,
            entity.DisplayName,
            entity.Status,
            entity.CreatedAtUtc,
            entity.ActivatedAtUtc,
            entity.SuspendedAtUtc,
            entity.DeactivatedAtUtc,
            entity.SecurityVersion);
}

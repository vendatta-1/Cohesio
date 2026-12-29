using System;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Application.Academy.Accounts;

/// <summary>Read-model DTO representing an <see cref="AcademyAccount"/> without exposing authentication secrets.</summary>
public sealed record AcademyAccountDto(
    Guid Id,
    Guid AcademyId,
    Guid IdentityUserId,
    string LoginIdentifier,
    string? Email,
    bool EmailConfirmed,
    AcademyAccountStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ActivatedAtUtc,
    DateTimeOffset? SuspendedAtUtc,
    DateTimeOffset? DeactivatedAtUtc,
    long SecurityStampVersion)
{
    /// <summary>Maps an <see cref="AcademyAccount"/> aggregate to a safe presentation DTO.</summary>
    public static AcademyAccountDto FromEntity(AcademyAccount entity) =>
        new(
            entity.Id.Value,
            entity.AcademyId,
            entity.IdentityUserId.Value,
            entity.LoginIdentifier,
            entity.Email,
            entity.EmailConfirmed,
            entity.Status,
            entity.CreatedAtUtc,
            entity.ActivatedAtUtc,
            entity.SuspendedAtUtc,
            entity.DeactivatedAtUtc,
            entity.SecurityStampVersion);
}

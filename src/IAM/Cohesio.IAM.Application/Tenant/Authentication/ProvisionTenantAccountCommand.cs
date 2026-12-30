using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Control Plane command to atomically provision a new Tenant Administration account with isolated
/// ASP.NET Core Identity credentials (<c>TenantIdentityUser</c>), a <c>TenantAccount</c>,
/// and an optional initial <c>TenantMembership</c> for <paramref name="InitialTenantId"/>.
/// The initial password is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ProvisionTenantAccountCommand(
    string Email,
    string DisplayName,
    string InitialPassword,
    Guid? InitialTenantId = null,
    bool ActivateImmediately = true,
    bool RequireEmailConfirmation = true) : ICommand<Guid>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ProvisionTenantAccountCommand)} {{ Email = {Email}, DisplayName = {DisplayName}, InitialPassword = [REDACTED], InitialTenantId = {InitialTenantId}, ActivateImmediately = {ActivateImmediately}, RequireEmailConfirmation = {RequireEmailConfirmation} }}";
}

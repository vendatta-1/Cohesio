using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Platform-initiated command that ensures the Tenant IAM permission catalog and system-defined
/// <c>tenant_admin</c> role exist, provisions a Tenant administrator account with membership in
/// <paramref name="TenantId"/>, assigns full Tenant permissions, and optionally dispatches an email verification link.
/// </summary>
public sealed record BootstrapTenantAdministratorCommand(
    Guid TenantId,
    string Email,
    string DisplayName,
    string InitialPassword,
    bool ActivateImmediately = true,
    bool RequireEmailConfirmation = true) : ICommand<Guid>
{
    /// <summary>Redacts <see cref="InitialPassword"/> from logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(BootstrapTenantAdministratorCommand)} {{ TenantId = {TenantId}, Email = {Email}, DisplayName = {DisplayName}, InitialPassword = [REDACTED], ActivateImmediately = {ActivateImmediately}, RequireEmailConfirmation = {RequireEmailConfirmation} }}";
}

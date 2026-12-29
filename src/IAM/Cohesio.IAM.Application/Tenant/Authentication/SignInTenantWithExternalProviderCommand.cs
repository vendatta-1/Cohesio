using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to authenticate an existing Tenant account using verified external provider claims (Google or GitHub).
/// </summary>
/// <param name="Claims">Verified identity assertion from the external authentication provider.</param>
/// <param name="RequestedTenantId">Optional Tenant identifier to bind into the issued token when an active membership exists.</param>
/// <param name="UserAgent">Optional client User-Agent metadata.</param>
/// <param name="IpAddress">Optional client IP address metadata.</param>
public sealed record SignInTenantWithExternalProviderCommand(
    ExternalIdentityClaimsDto Claims,
    Guid? RequestedTenantId = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>;

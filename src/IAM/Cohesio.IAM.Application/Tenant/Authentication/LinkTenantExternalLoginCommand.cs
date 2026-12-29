using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to link a verified external authentication provider identity (Google/GitHub) to the authenticated Tenant Account.
/// </summary>
/// <param name="Claims">Verified external provider identity assertion.</param>
public sealed record LinkTenantExternalLoginCommand(ExternalIdentityClaimsDto Claims) : ICommand;

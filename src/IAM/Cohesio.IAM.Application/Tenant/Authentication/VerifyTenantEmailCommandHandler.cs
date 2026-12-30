using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Handles <see cref="VerifyTenantEmailCommand"/> via <see cref="ITenantAuthenticationService"/>.</summary>
public sealed class VerifyTenantEmailCommandHandler(
    ITenantAuthenticationService authenticationService) : ICommandHandler<VerifyTenantEmailCommand>
{
    /// <summary>Confirms the Tenant account's email address and activates pending account &amp; memberships.</summary>
    public Task<Result> Handle(VerifyTenantEmailCommand request, CancellationToken cancellationToken) =>
        authenticationService.VerifyEmailAsync(request.Email, request.Token, cancellationToken);
}

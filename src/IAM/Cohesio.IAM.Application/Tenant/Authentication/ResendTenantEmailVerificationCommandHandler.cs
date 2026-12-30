using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Handles <see cref="ResendTenantEmailVerificationCommand"/> with anti-enumeration semantics.</summary>
public sealed class ResendTenantEmailVerificationCommandHandler(
    ITenantAuthenticationService authenticationService) : ICommandHandler<ResendTenantEmailVerificationCommand>
{
    /// <summary>Queues a fresh email confirmation token if an unconfirmed Tenant Account exists for the supplied email.</summary>
    public Task<Result> Handle(ResendTenantEmailVerificationCommand request, CancellationToken cancellationToken) =>
        authenticationService.ResendEmailVerificationAsync(request.Email, cancellationToken);
}

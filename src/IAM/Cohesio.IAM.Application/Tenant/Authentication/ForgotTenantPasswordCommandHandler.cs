using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ForgotTenantPasswordCommand"/> without disclosing whether the email belongs to an account.
/// </summary>
public sealed class ForgotTenantPasswordCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<ForgotTenantPasswordCommand>
{
    /// <summary>Initiates Tenant Account password recovery.</summary>
    public Task<Result> Handle(
        ForgotTenantPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ForgotPasswordAsync(request.Email, cancellationToken);
    }
}

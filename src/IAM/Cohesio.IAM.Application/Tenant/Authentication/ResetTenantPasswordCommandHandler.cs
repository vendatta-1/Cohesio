using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ResetTenantPasswordCommand"/> by verifying the hashed opaque token and revoking active sessions.
/// </summary>
public sealed class ResetTenantPasswordCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<ResetTenantPasswordCommand>
{
    /// <summary>Resets a Tenant Account's password using a single-use opaque token.</summary>
    public Task<Result> Handle(
        ResetTenantPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ResetPasswordAsync(
            request.Token,
            request.NewPassword,
            cancellationToken);
    }
}

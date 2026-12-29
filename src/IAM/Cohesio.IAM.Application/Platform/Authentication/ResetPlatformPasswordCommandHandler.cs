using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ResetPlatformPasswordCommand"/> by verifying the hashed opaque token,
/// replacing the password via ASP.NET Core Identity, and revoking active Platform sessions.
/// </summary>
public sealed class ResetPlatformPasswordCommandHandler(
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<ResetPlatformPasswordCommand>
{
    /// <summary>Executes Platform Operator password reset.</summary>
    public Task<Result> Handle(
        ResetPlatformPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ResetPasswordAsync(
            request.Token,
            request.NewPassword,
            cancellationToken);
    }
}

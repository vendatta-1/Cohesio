using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ForgotPlatformPasswordCommand"/> with anti-enumeration semantics.
/// </summary>
public sealed class ForgotPlatformPasswordCommandHandler(
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<ForgotPlatformPasswordCommand>
{
    /// <summary>Dispatches a password recovery notification when an eligible operator exists.</summary>
    public Task<Result> Handle(
        ForgotPlatformPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ForgotPasswordAsync(request.Email, cancellationToken);
    }
}

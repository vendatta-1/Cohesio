using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>Handles <see cref="VerifyPlatformEmailCommand"/> via <see cref="IPlatformAuthenticationService"/>.</summary>
public sealed class VerifyPlatformEmailCommandHandler(
    IPlatformAuthenticationService authenticationService) : ICommandHandler<VerifyPlatformEmailCommand>
{
    /// <summary>Confirms the operator's email address and activates pending accounts.</summary>
    public Task<Result> Handle(VerifyPlatformEmailCommand request, CancellationToken cancellationToken) =>
        authenticationService.VerifyEmailAsync(request.Email, request.Token, cancellationToken);
}

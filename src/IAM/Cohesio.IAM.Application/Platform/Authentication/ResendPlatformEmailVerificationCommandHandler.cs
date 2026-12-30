using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>Handles <see cref="ResendPlatformEmailVerificationCommand"/> with anti-enumeration semantics.</summary>
public sealed class ResendPlatformEmailVerificationCommandHandler(
    IPlatformAuthenticationService authenticationService) : ICommandHandler<ResendPlatformEmailVerificationCommand>
{
    /// <summary>Queues a fresh email confirmation token if an unconfirmed Platform Operator exists for the supplied email.</summary>
    public Task<Result> Handle(ResendPlatformEmailVerificationCommand request, CancellationToken cancellationToken) =>
        authenticationService.ResendEmailVerificationAsync(request.Email, cancellationToken);
}

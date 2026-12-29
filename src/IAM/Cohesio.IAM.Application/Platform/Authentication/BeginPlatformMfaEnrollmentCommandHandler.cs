using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="BeginPlatformMfaEnrollmentCommand"/> by generating a TOTP authenticator key and URI.
/// </summary>
public sealed class BeginPlatformMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<BeginPlatformMfaEnrollmentCommand, MfaEnrollmentDto>
{
    /// <summary>Starts MFA enrollment for the authenticated Platform Operator.</summary>
    public Task<Result<MfaEnrollmentDto>> Handle(
        BeginPlatformMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaEnrollmentDto>(actorResult.Error));

        return authenticationService.BeginMfaEnrollmentAsync(actorResult.Value.ActorId, cancellationToken);
    }
}

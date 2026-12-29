using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="BeginAcademyMfaEnrollmentCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class BeginAcademyMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<BeginAcademyMfaEnrollmentCommand, MfaEnrollmentDto>
{
    /// <summary>Begins TOTP MFA enrollment.</summary>
    public Task<Result<MfaEnrollmentDto>> Handle(
        BeginAcademyMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaEnrollmentDto>(actorResult.Error));

        return authenticationService.BeginMfaEnrollmentAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            cancellationToken);
    }
}

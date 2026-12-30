using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LinkAcademyVerifiedExternalProviderCommand"/> by verifying the external provider
/// assertion server-side and linking the immutable subject to the authenticated Academy account.
/// </summary>
public sealed class LinkAcademyVerifiedExternalProviderCommandHandler(
    ICurrentActor currentActor,
    IExternalIdentityVerifier externalVerifier,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LinkAcademyVerifiedExternalProviderCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(
        LinkAcademyVerifiedExternalProviderCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        Result<ExternalIdentityClaimsDto> claimsResult;
        if (request.Provider == ExternalAuthProvider.Google)
        {
            claimsResult = await externalVerifier.VerifyGoogleIdTokenAsync(request.IdToken!, cancellationToken);
        }
        else
        {
            var stateValid = await externalVerifier.ValidateAndConsumeOAuthStateAsync(
                request.State!,
                IdentityContext.Academy,
                ExternalAuthProvider.GitHub,
                expectedContextId: request.AcademyId,
                cancellationToken);

            if (!stateValid)
                return Result.Failure(IamAuthErrors.ExternalStateInvalid());

            claimsResult = await externalVerifier.ExchangeGitHubCodeAsync(
                request.Code!,
                request.RedirectUri!,
                request.CodeVerifier,
                cancellationToken);
        }

        if (claimsResult.IsFailure)
            return Result.Failure(claimsResult.Error);

        return await authenticationService.LinkExternalLoginAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            claimsResult.Value,
            cancellationToken);
    }
}

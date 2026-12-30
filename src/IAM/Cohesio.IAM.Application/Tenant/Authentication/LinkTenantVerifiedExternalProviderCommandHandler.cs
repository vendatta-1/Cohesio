using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="LinkTenantVerifiedExternalProviderCommand"/> by verifying the external provider
/// assertion server-side and linking the immutable subject to the authenticated Tenant account.
/// </summary>
public sealed class LinkTenantVerifiedExternalProviderCommandHandler(
    ICurrentActor currentActor,
    IExternalIdentityVerifier externalVerifier,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<LinkTenantVerifiedExternalProviderCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(
        LinkTenantVerifiedExternalProviderCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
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
                IdentityContext.Tenant,
                ExternalAuthProvider.GitHub,
                expectedContextId: null,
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
            actorResult.Value.ActorId,
            claimsResult.Value,
            cancellationToken);
    }
}

using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="SignInTenantWithGitHubCommand"/> by validating CSRF state, exchanging the GitHub code
/// server-side, and signing in the linked Tenant account.
/// </summary>
public sealed class SignInTenantWithGitHubCommandHandler(
    IExternalIdentityVerifier externalVerifier,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<SignInTenantWithGitHubCommand, AuthSignInOutcomeDto>
{
    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> Handle(
        SignInTenantWithGitHubCommand request,
        CancellationToken cancellationToken)
    {
        var stateValid = await externalVerifier.ValidateAndConsumeOAuthStateAsync(
            request.State,
            IdentityContext.Tenant,
            ExternalAuthProvider.GitHub,
            expectedContextId: null,
            cancellationToken);

        if (!stateValid)
            return Result.Failure<AuthSignInOutcomeDto>(IamAuthErrors.ExternalStateInvalid());

        var claimsResult = await externalVerifier.ExchangeGitHubCodeAsync(
            request.Code,
            request.RedirectUri,
            request.CodeVerifier,
            cancellationToken);

        if (claimsResult.IsFailure)
            return Result.Failure<AuthSignInOutcomeDto>(claimsResult.Error);

        return await authenticationService.SignInWithExternalProviderAsync(
            claimsResult.Value,
            request.RequestedTenantId,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}

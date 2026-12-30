using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LoginAcademyWithGitHubCommand"/> by validating Academy-bound CSRF state,
/// exchanging the GitHub code server-side, and signing in the linked Academy account.
/// </summary>
public sealed class LoginAcademyWithGitHubCommandHandler(
    IExternalIdentityVerifier externalVerifier,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LoginAcademyWithGitHubCommand, AuthSignInOutcomeDto>
{
    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> Handle(
        LoginAcademyWithGitHubCommand request,
        CancellationToken cancellationToken)
    {
        var stateValid = await externalVerifier.ValidateAndConsumeOAuthStateAsync(
            request.State,
            IdentityContext.Academy,
            ExternalAuthProvider.GitHub,
            expectedContextId: request.AcademyId,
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

        return await authenticationService.LoginWithExternalProviderAsync(
            request.AcademyId,
            claimsResult.Value,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}

using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="SignInTenantWithGoogleCommand"/> by verifying the Google ID token via JWKS
/// and delegating verified claims to <see cref="ITenantAuthenticationService"/>.
/// </summary>
public sealed class SignInTenantWithGoogleCommandHandler(
    IExternalIdentityVerifier externalVerifier,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<SignInTenantWithGoogleCommand, AuthSignInOutcomeDto>
{
    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> Handle(
        SignInTenantWithGoogleCommand request,
        CancellationToken cancellationToken)
    {
        var claimsResult = await externalVerifier.VerifyGoogleIdTokenAsync(request.IdToken, cancellationToken);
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

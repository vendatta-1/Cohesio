using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LoginAcademyWithGoogleCommand"/> by verifying the Google ID token via JWKS
/// and delegating verified claims to <see cref="IAcademyAuthenticationService"/>.
/// </summary>
public sealed class LoginAcademyWithGoogleCommandHandler(
    IExternalIdentityVerifier externalVerifier,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LoginAcademyWithGoogleCommand, AuthSignInOutcomeDto>
{
    /// <inheritdoc />
    public async Task<Result<AuthSignInOutcomeDto>> Handle(
        LoginAcademyWithGoogleCommand request,
        CancellationToken cancellationToken)
    {
        var claimsResult = await externalVerifier.VerifyGoogleIdTokenAsync(request.IdToken, cancellationToken);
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

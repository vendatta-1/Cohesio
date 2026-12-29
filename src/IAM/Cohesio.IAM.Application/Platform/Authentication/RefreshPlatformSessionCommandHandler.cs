using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="RefreshPlatformSessionCommand"/> by rotating the refresh token and enforcing token-family replay detection.
/// </summary>
public sealed class RefreshPlatformSessionCommandHandler(
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<RefreshPlatformSessionCommand, AuthTokenPairDto>
{
    /// <summary>Refreshes a Platform Operator session.</summary>
    public Task<Result<AuthTokenPairDto>> Handle(
        RefreshPlatformSessionCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.RefreshSessionAsync(
            request.RefreshToken,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}

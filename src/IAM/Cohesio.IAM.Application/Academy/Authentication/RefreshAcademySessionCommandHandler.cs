using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="RefreshAcademySessionCommand"/> with refresh token rotation and replay detection.
/// </summary>
public sealed class RefreshAcademySessionCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<RefreshAcademySessionCommand, AuthTokenPairDto>
{
    /// <summary>Refreshes an Academy session.</summary>
    public Task<Result<AuthTokenPairDto>> Handle(
        RefreshAcademySessionCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.RefreshSessionAsync(
            request.AcademyId,
            request.RefreshToken,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}

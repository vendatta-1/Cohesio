using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="RefreshTenantSessionCommand"/> by rotating the refresh token and enforcing token-family replay detection.
/// </summary>
public sealed class RefreshTenantSessionCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<RefreshTenantSessionCommand, AuthTokenPairDto>
{
    /// <summary>Refreshes a Tenant session.</summary>
    public Task<Result<AuthTokenPairDto>> Handle(
        RefreshTenantSessionCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.RefreshSessionAsync(
            request.RefreshToken,
            request.RequestedTenantId,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}

using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;


namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="BeginTenantMfaEnrollmentCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class BeginTenantMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<BeginTenantMfaEnrollmentCommand, MfaEnrollmentDto>
{
    /// <summary>Starts TOTP MFA enrollment.</summary>
    public Task<Result<MfaEnrollmentDto>> Handle(
        BeginTenantMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaEnrollmentDto>(actorResult.Error));

        return authenticationService.BeginMfaEnrollmentAsync(actorResult.Value.ActorId, cancellationToken);
    }
}

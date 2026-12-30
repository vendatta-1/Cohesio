using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ProvisionAcademyAccountCommand"/> for authorized Academy administrators.
/// </summary>
public sealed class ProvisionAcademyAccountCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<ProvisionAcademyAccountCommand, Guid>
{
    /// <summary>Provisions an Academy account, membership, and isolated Identity credentials.</summary>
    public Task<Result<Guid>> Handle(
        ProvisionAcademyAccountCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<Guid>(actorResult.Error));

        return authenticationService.ProvisionAccountAsync(
            request.AcademyId,
            request.Email,
            request.DisplayName,
            request.InitialPassword,
            request.ActivateImmediately,
            actorResult.Value,
            request.RequireEmailConfirmation,
            cancellationToken);
    }
}

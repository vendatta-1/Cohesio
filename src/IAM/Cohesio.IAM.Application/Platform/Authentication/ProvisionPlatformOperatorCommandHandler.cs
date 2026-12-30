using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ProvisionPlatformOperatorCommand"/> by creating both the isolated Platform Identity user
/// and the linked <c>PlatformOperator</c> domain aggregate.
/// </summary>
public sealed class ProvisionPlatformOperatorCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<ProvisionPlatformOperatorCommand, Guid>
{
    /// <summary>Provisions a Platform Operator with login credentials.</summary>
    public Task<Result<Guid>> Handle(
        ProvisionPlatformOperatorCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<Guid>(actorResult.Error));

        return authenticationService.ProvisionOperatorAsync(
            request.Email,
            request.DisplayName,
            request.InitialPassword,
            request.ActivateImmediately,
            actorResult.Value,
            request.RequireEmailConfirmation,
            cancellationToken);
    }
}

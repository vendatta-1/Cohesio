using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="GetCurrentAcademyAccountQuery"/> for the authenticated Academy account.
/// </summary>
public sealed class GetCurrentAcademyAccountQueryHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : IQueryHandler<GetCurrentAcademyAccountQuery, AcademyCurrentAccountDto>
{
    /// <summary>Retrieves the current Academy account summary.</summary>
    public Task<Result<AcademyCurrentAccountDto>> Handle(
        GetCurrentAcademyAccountQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<AcademyCurrentAccountDto>(actorResult.Error));

        return authenticationService.GetCurrentAccountAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            cancellationToken);
    }
}

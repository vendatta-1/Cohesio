using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Branches;

/// <summary>Handles <see cref="CreateBranchCommand"/> enforcing Academy ownership and plan branch limits.</summary>
public sealed class CreateBranchCommandHandler(
    ITenancyRepository repository,
    ITenancyUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock,
    ITenantEntitlementChecker? entitlementChecker = null) : ICommandHandler<CreateBranchCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateBranchCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(TenancyErrors.ActorRequired());

        var academy = await repository.GetAcademyByIdAsync(request.AcademyId, cancellationToken);
        if (academy is null || (actor.IdentityContext == IdentityContext.Tenant && academy.TenantId != actor.ContextId))
            return Result.Failure<Guid>(TenancyErrors.AcademyNotFound(request.AcademyId));

        if (entitlementChecker is not null)
        {
            var currentCount = await repository.CountNonArchivedBranchesAsync(request.AcademyId, cancellationToken);
            if (!await entitlementChecker.CanCreateBranchAsync(academy.TenantId, currentCount, cancellationToken))
                return Result.Failure<Guid>(TenancyErrors.PlanLimitExceeded("Current subscription plan does not permit creating additional Branches."));
        }

        var branch = Branch.Create(Guid.NewGuid(), request.AcademyId, request.Name, request.Code, request.Location, clock.UtcNow, actor);
        await repository.AddBranchAsync(branch, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(branch.Id);
    }
}

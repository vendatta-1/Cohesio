using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Handles <see cref="CreateTenantCommand"/>.</summary>
public sealed class CreateTenantCommandHandler(
    ITenancyRepository repository,
    ITenancyUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateTenantCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(TenancyErrors.ActorRequired());

        var normalized = request.Name.Trim().ToUpperInvariant();
        if (await repository.TenantNameExistsAsync(normalized, cancellationToken))
            return Result.Failure<Guid>(TenancyErrors.TenantNameExists(request.Name));

        var tenant = Tenant.Create(Guid.NewGuid(), request.Name, request.LegalName, request.OrganizationType, clock.UtcNow, currentActor.Actor);
        await repository.AddTenantAsync(tenant, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(tenant.Id);
    }
}

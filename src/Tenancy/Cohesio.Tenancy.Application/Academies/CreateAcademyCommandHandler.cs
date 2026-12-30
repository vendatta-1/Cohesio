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

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Handles <see cref="CreateAcademyCommand"/> with commercial plan entitlement enforcement.</summary>
public sealed class CreateAcademyCommandHandler(
    ITenancyRepository repository,
    ITenancyUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock,
    ITenantEntitlementChecker? entitlementChecker = null) : ICommandHandler<CreateAcademyCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateAcademyCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(TenancyErrors.ActorRequired());

        var tenantId = actor.IdentityContext == IdentityContext.Tenant ? actor.ContextId!.Value : request.TenantId;
        var tenant = await repository.GetTenantByIdAsync(tenantId, cancellationToken);
        if (tenant is null || tenant.Status != TenantStatus.Active)
            return Result.Failure<Guid>(TenancyErrors.TenantNotFound(tenantId));

        if (entitlementChecker is not null)
        {
            var currentCount = await repository.CountNonArchivedAcademiesAsync(tenantId, cancellationToken);
            if (!await entitlementChecker.CanCreateAcademyAsync(tenantId, currentCount, cancellationToken))
                return Result.Failure<Guid>(TenancyErrors.PlanLimitExceeded("Current subscription plan does not permit creating additional Academies."));
        }

        var now = clock.UtcNow;
        var academy = Academy.Create(Guid.NewGuid(), tenantId, request.Name, request.DisplayName, now, actor);
        await repository.AddAcademyAsync(academy, cancellationToken);

        var dbId = string.IsNullOrWhiteSpace(request.DatabaseIdentifier)
            ? $"cohesio_academy_{academy.Id:N}"
            : request.DatabaseIdentifier;
        await repository.AddDatabaseRegistrationAsync(
            AcademyDatabaseRegistration.Create(Guid.NewGuid(), academy.Id, dbId, $"AcademyDatabases:{academy.Id}", now, actor),
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.PrimaryHostname))
        {
            var normalizedHost = request.PrimaryHostname.Trim().ToLowerInvariant();
            if (await repository.HostnameExistsAsync(normalizedHost, cancellationToken))
                return Result.Failure<Guid>(TenancyErrors.HostnameExists(normalizedHost));

            await repository.AddDomainAsync(
                AcademyDomain.Create(Guid.NewGuid(), academy.Id, normalizedHost, AcademyDomainType.PlatformManagedSubdomain, isPrimary: true, now, actor),
                cancellationToken);
        }

        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(academy.Id);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Handles <see cref="RegisterAcademyDomainCommand"/>.</summary>
public sealed class RegisterAcademyDomainCommandHandler(
    ITenancyRepository repository,
    ITenancyUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RegisterAcademyDomainCommand, Guid>
{
    public async Task<Result<Guid>> Handle(RegisterAcademyDomainCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(TenancyErrors.ActorRequired());

        var academy = await repository.GetAcademyByIdAsync(request.AcademyId, cancellationToken);
        if (academy is null || (actor.IdentityContext == IdentityContext.Tenant && academy.TenantId != actor.ContextId))
            return Result.Failure<Guid>(TenancyErrors.AcademyNotFound(request.AcademyId));

        var normalizedHost = request.Hostname.Trim().ToLowerInvariant();
        if (await repository.HostnameExistsAsync(normalizedHost, cancellationToken))
            return Result.Failure<Guid>(TenancyErrors.HostnameExists(normalizedHost));

        var now = clock.UtcNow;
        if (request.IsPrimary)
        {
            var primaries = await repository.GetPrimaryDomainsAsync(request.AcademyId, cancellationToken);
            foreach (var p in primaries)
                p.SetPrimary(false, now, actor);
        }

        var domain = AcademyDomain.Create(Guid.NewGuid(), request.AcademyId, normalizedHost, request.DomainType, request.IsPrimary, now, actor);
        await repository.AddDomainAsync(domain, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(domain.Id);
    }
}

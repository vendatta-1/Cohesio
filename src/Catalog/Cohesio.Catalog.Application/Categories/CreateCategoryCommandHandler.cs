using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Errors;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Categories;

/// <summary>Handles <see cref="CreateCategoryCommand"/>.</summary>
public sealed class CreateCategoryCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreateCategoryCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(CatalogErrors.ActorRequired());

        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await catalogRepository.CategorySlugExistsAsync(request.AcademyId, slug, cancellationToken))
            return Result.Failure<Guid>(CatalogErrors.CategorySlugConflict(slug));

        var category = CourseCategory.Create(
            Guid.NewGuid(),
            request.AcademyId,
            request.Name,
            slug,
            request.Description,
            request.ParentCategoryId,
            request.SortOrder,
            clock.UtcNow,
            currentActor.Actor);

        await catalogRepository.AddCategoryAsync(category, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(category.Id);
    }
}

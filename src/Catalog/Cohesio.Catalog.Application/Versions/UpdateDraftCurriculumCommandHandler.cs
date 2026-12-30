using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Errors;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Handles <see cref="UpdateDraftCurriculumCommand"/>, rejecting mutation if the version is already Published or Archived.</summary>
public sealed class UpdateDraftCurriculumCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<UpdateDraftCurriculumCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateDraftCurriculumCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(CatalogErrors.ActorRequired());

        var version = await catalogRepository.GetVersionByIdAsync(request.AcademyId, request.CourseId, request.VersionId, cancellationToken);
        if (version is null)
            return Result.Failure(CatalogErrors.VersionNotFound(request.VersionId));

        if (version.Status != CourseVersionStatus.Draft)
            return Result.Failure(CatalogErrors.VersionImmutable());

        var now = clock.UtcNow;
        var actor = currentActor.Actor;

        var outcomes = new List<LearningOutcome>();
        if (request.LearningOutcomes is not null)
        {
            for (var i = 0; i < request.LearningOutcomes.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(request.LearningOutcomes[i]))
                {
                    outcomes.Add(LearningOutcome.Create(Guid.NewGuid(), request.AcademyId, version.Id, request.LearningOutcomes[i], i + 1, now, actor));
                }
            }
        }

        var sections = new List<CurriculumSection>();
        var lessons = new List<CurriculumLesson>();
        var blocks = new List<ContentBlock>();

        for (var sIdx = 0; sIdx < request.Sections.Count; sIdx++)
        {
            var sIn = request.Sections[sIdx];
            var section = CurriculumSection.Create(Guid.NewGuid(), request.AcademyId, version.Id, sIn.Title, sIn.Summary, sIdx + 1, now, actor);
            sections.Add(section);

            for (var lIdx = 0; lIdx < sIn.Lessons.Count; lIdx++)
            {
                var lIn = sIn.Lessons[lIdx];
                var lesson = CurriculumLesson.Create(Guid.NewGuid(), request.AcademyId, version.Id, section.Id, lIn.Title, lIn.Summary, lIn.EstimatedDurationMinutes, lIn.IsPreviewable, lIdx + 1, now, actor);
                lessons.Add(lesson);

                if (lIn.Blocks is not null)
                {
                    for (var bIdx = 0; bIdx < lIn.Blocks.Count; bIdx++)
                    {
                        var bIn = lIn.Blocks[bIdx];
                        blocks.Add(ContentBlock.Create(Guid.NewGuid(), request.AcademyId, lesson.Id, bIn.BlockType, bIn.Title, bIn.TextContent, bIn.MediaUrl, bIdx + 1, now, actor));
                    }
                }
            }
        }

        await catalogRepository.ReplaceDraftCurriculumAsync(version.Id, outcomes, sections, lessons, blocks, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

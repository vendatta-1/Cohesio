using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Archives a course so it can no longer be published or offered for new cohorts.</summary>
public sealed record ArchiveCourseCommand(Guid AcademyId, Guid CourseId) : ICommand;

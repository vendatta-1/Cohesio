using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Seals and publishes a Draft <see cref="Domain.CourseVersion"/> and promotes it as the course's active version.</summary>
public sealed record PublishCourseVersionCommand(Guid AcademyId, Guid CourseId, Guid VersionId) : ICommand;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Publishes a Draft <see cref="Domain.CourseOffering"/>.</summary>
public sealed record PublishCourseOfferingCommand(Guid AcademyId, Guid OfferingId) : ICommand;

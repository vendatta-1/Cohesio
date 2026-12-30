using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Approves a pending <see cref="Domain.BranchCourseAvailability"/> record.</summary>
public sealed record ApproveBranchAvailabilityCommand(
    Guid AcademyId,
    Guid AvailabilityId,
    string? Notes) : ICommand;

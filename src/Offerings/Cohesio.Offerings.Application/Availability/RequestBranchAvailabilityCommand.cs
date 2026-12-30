using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Requests (or directly approves) authorization for a Branch to offer a Course.</summary>
public sealed record RequestBranchAvailabilityCommand(
    Guid AcademyId,
    Guid BranchId,
    Guid CourseId,
    string? Notes,
    bool AutoApprove) : ICommand<Guid>;

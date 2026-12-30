using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Creates a new Draft <see cref="Domain.CourseOffering"/> pinned to an approved Branch and Published CourseVersion.</summary>
public sealed record CreateCourseOfferingCommand(
    Guid AcademyId,
    Guid BranchId,
    Guid CourseId,
    Guid CourseVersionId,
    string Title,
    OfferingDeliveryMode DeliveryMode,
    decimal PriceAmount,
    string? Currency,
    int? CapacityLimit) : ICommand<Guid>;

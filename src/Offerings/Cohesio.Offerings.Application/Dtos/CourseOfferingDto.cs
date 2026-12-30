using System;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Read model representing a <see cref="CourseOffering"/>.</summary>
public sealed record CourseOfferingDto(
    Guid Id,
    Guid AcademyId,
    Guid BranchId,
    Guid CourseId,
    Guid CourseVersionId,
    string Title,
    OfferingDeliveryMode DeliveryMode,
    decimal PriceAmount,
    string Currency,
    int? CapacityLimit,
    OfferingStatus Status)
{
    /// <summary>Maps a domain <see cref="CourseOffering"/> into a DTO.</summary>
    public static CourseOfferingDto FromEntity(CourseOffering o) =>
        new(o.Id, o.AcademyId, o.BranchId, o.CourseId, o.CourseVersionId, o.Title, o.DeliveryMode, o.PriceAmount, o.Currency, o.CapacityLimit, o.Status);
}

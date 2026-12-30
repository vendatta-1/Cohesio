using System.Collections.Generic;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Public storefront read model pairing a Published <see cref="CourseOfferingDto"/> with its open Cohorts.</summary>
public sealed record PublicOfferingDto(
    CourseOfferingDto Offering,
    IReadOnlyList<CohortDto> Cohorts);

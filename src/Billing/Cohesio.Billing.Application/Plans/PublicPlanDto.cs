using System;
using Cohesio.Billing.Domain;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Public or admin representation of a Plan and its current published commercial version.</summary>
public sealed record PublicPlanDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? CurrentVersionId,
    decimal? Price,
    string? Currency,
    BillingInterval? BillingInterval,
    int? MaxAcademies,
    int? MaxBranchesPerAcademy,
    int? MaxUsers);

using System;
using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Command to create a commercial Plan together with its initial published PlanVersion.</summary>
public sealed record CreatePlanCommand(
    string Code,
    string Name,
    string? Description,
    decimal Price,
    string Currency = "USD",
    BillingInterval BillingInterval = BillingInterval.Monthly,
    int MaxAcademies = 3,
    int MaxBranchesPerAcademy = 5,
    int MaxUsers = 500) : ICommand<Guid>;

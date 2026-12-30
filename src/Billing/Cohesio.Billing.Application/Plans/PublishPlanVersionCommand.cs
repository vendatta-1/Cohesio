using System;
using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Command to publish a new immutable PlanVersion on an existing Plan.</summary>
public sealed record PublishPlanVersionCommand(
    Guid PlanId,
    decimal Price,
    string Currency = "USD",
    BillingInterval BillingInterval = BillingInterval.Monthly,
    int MaxAcademies = 3,
    int MaxBranchesPerAcademy = 5,
    int MaxUsers = 500) : ICommand<Guid>;

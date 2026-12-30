using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Public query listing active SaaS Plans and their current published pricing versions.</summary>
public sealed record ListPublicPlansQuery : IQuery<IReadOnlyList<PublicPlanDto>>;

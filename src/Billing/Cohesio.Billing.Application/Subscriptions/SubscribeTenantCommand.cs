using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Command for a Tenant to subscribe to or switch to a published PlanVersion.</summary>
public sealed record SubscribeTenantCommand(Guid PlanVersionId, bool StartAsTrial = false) : ICommand<Guid>;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.Reactivate;

/// <summary>
/// Command requesting reactivation of a previously suspended Tenant account.
/// </summary>
/// <param name="AccountId">The unique identifier of the suspended Tenant account.</param>
public sealed record ReactivateTenantAccountCommand(Guid AccountId) : ICommand;

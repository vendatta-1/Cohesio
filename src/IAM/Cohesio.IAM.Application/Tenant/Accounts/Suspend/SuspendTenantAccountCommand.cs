using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.Suspend;

/// <summary>
/// Command requesting temporary administrative suspension of a <see cref="Cohesio.IAM.Domain.Tenant.Accounts.TenantAccount"/>.
/// </summary>
/// <param name="AccountId">The unique identifier of the Tenant account to suspend.</param>
public sealed record SuspendTenantAccountCommand(Guid AccountId) : ICommand;

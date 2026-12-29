using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.Deactivate;

/// <summary>
/// Command requesting permanent deactivation of a Tenant administrative account.
/// </summary>
/// <param name="AccountId">The unique identifier of the Tenant account to deactivate.</param>
public sealed record DeactivateTenantAccountCommand(Guid AccountId) : ICommand;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.Activate;

public sealed record ActivateTenantAccountCommand(Guid AccountId) : ICommand;

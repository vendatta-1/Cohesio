using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.Create;

public sealed record CreateTenantAccountCommand(
    Guid IdentityUserId,
    string DisplayName,
    string ContactEmail) : ICommand<Guid>;

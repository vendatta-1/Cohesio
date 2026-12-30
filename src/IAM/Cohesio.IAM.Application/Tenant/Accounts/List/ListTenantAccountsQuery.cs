using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.List;

/// <summary>Lists all Tenant administration accounts.</summary>
public sealed record ListTenantAccountsQuery : IQuery<IReadOnlyList<TenantAccountDto>>;

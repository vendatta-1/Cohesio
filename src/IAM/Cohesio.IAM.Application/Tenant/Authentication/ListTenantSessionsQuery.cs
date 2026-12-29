using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Query to list safe session metadata for the authenticated Tenant Account.
/// </summary>
public sealed record ListTenantSessionsQuery : IQuery<IReadOnlyList<AuthSessionDto>>;

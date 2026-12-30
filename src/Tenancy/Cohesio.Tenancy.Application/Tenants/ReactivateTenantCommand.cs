using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Command to reactivate a suspended Tenant.</summary>
public sealed record ReactivateTenantCommand(Guid TenantId) : ICommand;

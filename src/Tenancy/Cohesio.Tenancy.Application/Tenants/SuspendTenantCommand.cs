using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Command to suspend an active Tenant.</summary>
public sealed record SuspendTenantCommand(Guid TenantId) : ICommand;

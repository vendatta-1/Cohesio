using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Command to create a new customer Tenant.</summary>
public sealed record CreateTenantCommand(string Name, string? LegalName = null, string? OrganizationType = null) : ICommand<Guid>;

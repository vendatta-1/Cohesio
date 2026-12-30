using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Command to provision a new Academy (plus DB registration and optional primary subdomain) under a Tenant.</summary>
public sealed record CreateAcademyCommand(
    Guid TenantId,
    string Name,
    string? DisplayName = null,
    string? PrimaryHostname = null,
    string? DatabaseIdentifier = null) : ICommand<Guid>;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Command to register a subdomain or custom domain for an Academy.</summary>
public sealed record RegisterAcademyDomainCommand(
    Guid AcademyId,
    string Hostname,
    AcademyDomainType DomainType = AcademyDomainType.PlatformManagedSubdomain,
    bool IsPrimary = false) : ICommand<Guid>;

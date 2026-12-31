using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>
/// Anonymous discovery query returning safe public branding metadata for an active Academy.
/// </summary>
public sealed record GetPublicAcademyProfileQuery(Guid AcademyId)
    : IQuery<PublicAcademyProfileDto>;

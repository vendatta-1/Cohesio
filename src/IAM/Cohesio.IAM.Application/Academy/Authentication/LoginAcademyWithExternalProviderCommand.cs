using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to authenticate an existing Academy account using verified external provider claims (Google or GitHub).
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="Claims">Verified identity assertion from the external provider.</param>
/// <param name="UserAgent">Optional client User-Agent metadata.</param>
/// <param name="IpAddress">Optional client IP address metadata.</param>
public sealed record LoginAcademyWithExternalProviderCommand(
    Guid AcademyId,
    ExternalIdentityClaimsDto Claims,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>;

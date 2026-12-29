using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to link a verified external provider identity (Google or GitHub) to the authenticated Academy account.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="Claims">Verified identity assertion from the external provider.</param>
public sealed record LinkAcademyExternalLoginCommand(
    Guid AcademyId,
    ExternalIdentityClaimsDto Claims) : ICommand;

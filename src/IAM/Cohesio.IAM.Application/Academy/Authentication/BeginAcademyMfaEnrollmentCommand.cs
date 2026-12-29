using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to begin TOTP MFA enrollment for the currently authenticated Academy account.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
public sealed record BeginAcademyMfaEnrollmentCommand(Guid AcademyId) : ICommand<MfaEnrollmentDto>;

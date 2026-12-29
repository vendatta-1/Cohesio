using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to initiate Academy password recovery with anti-enumeration semantics.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="Email">Email address to send a single-use password reset token to if registered in this Academy.</param>
public sealed record ForgotAcademyPasswordCommand(
    Guid AcademyId,
    string Email) : ICommand;

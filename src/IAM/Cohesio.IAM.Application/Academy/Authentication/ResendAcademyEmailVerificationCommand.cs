using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Command requesting a fresh single-use email confirmation token for an unconfirmed Academy Account.</summary>
public sealed record ResendAcademyEmailVerificationCommand(Guid AcademyId, string Email) : ICommand;

using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Command requesting a fresh single-use email confirmation token for an unconfirmed Tenant Account.</summary>
public sealed record ResendTenantEmailVerificationCommand(string Email) : ICommand;

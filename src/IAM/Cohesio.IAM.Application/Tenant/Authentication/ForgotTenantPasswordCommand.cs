using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to initiate Tenant Account password recovery with anti-enumeration semantics.
/// </summary>
/// <param name="Email">Email address of the Tenant Account requesting password reset.</param>
public sealed record ForgotTenantPasswordCommand(string Email) : ICommand;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.Create;

/// <summary>Command registering a new Academy-local authentication account inside the resolved Academy database.</summary>
public sealed record CreateAcademyAccountCommand(
    Guid AcademyId,
    Guid IdentityUserId,
    string LoginIdentifier,
    string? Email) : ICommand<Guid>;

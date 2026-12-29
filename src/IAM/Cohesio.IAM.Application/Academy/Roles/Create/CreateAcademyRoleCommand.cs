using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Roles.Create;

/// <summary>Command creating a new Academy-local role inside the resolved Academy.</summary>
public sealed record CreateAcademyRoleCommand(
    Guid AcademyId,
    string Code,
    string Name,
    string Description,
    bool IsSystemRole = false,
    bool IsProtected = false) : ICommand<Guid>;

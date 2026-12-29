using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Memberships.Create;

/// <summary>Command creating an explicit Academy membership for an existing Academy account.</summary>
public sealed record CreateAcademyMembershipCommand(
    Guid AcademyId,
    Guid AcademyAccountId,
    bool ActivateImmediately = false) : ICommand<Guid>;

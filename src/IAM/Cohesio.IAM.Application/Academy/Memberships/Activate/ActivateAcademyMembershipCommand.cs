using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Memberships.Activate;

/// <summary>Command activating a pending Academy membership.</summary>
public sealed record ActivateAcademyMembershipCommand(Guid AcademyId, Guid MembershipId) : ICommand;

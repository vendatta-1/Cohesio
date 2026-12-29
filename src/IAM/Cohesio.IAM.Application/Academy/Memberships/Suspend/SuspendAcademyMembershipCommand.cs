using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Memberships.Suspend;

/// <summary>Command temporarily suspending an active Academy membership without deleting historical assignments.</summary>
public sealed record SuspendAcademyMembershipCommand(Guid AcademyId, Guid MembershipId) : ICommand;

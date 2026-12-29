using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Memberships.Revoke;

/// <summary>Command permanently revoking an Academy membership without deleting the account or Person records.</summary>
public sealed record RevokeAcademyMembershipCommand(Guid AcademyId, Guid MembershipId, string? Reason = null) : ICommand;

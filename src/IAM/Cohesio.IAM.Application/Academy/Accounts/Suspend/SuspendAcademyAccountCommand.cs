using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.Suspend;

/// <summary>Command administratively suspending an Academy account while keeping Person and academic history intact.</summary>
public sealed record SuspendAcademyAccountCommand(Guid AcademyId, Guid AccountId) : ICommand;

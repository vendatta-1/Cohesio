using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.Activate;

/// <summary>Command activating a pending Academy account so it becomes eligible for authentication.</summary>
public sealed record ActivateAcademyAccountCommand(Guid AcademyId, Guid AccountId) : ICommand;

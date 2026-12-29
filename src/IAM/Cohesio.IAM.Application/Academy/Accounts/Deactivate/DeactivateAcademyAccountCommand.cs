using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.Deactivate;

/// <summary>Command permanently deactivating an Academy account while preserving academic and audit records.</summary>
public sealed record DeactivateAcademyAccountCommand(Guid AcademyId, Guid AccountId) : ICommand;

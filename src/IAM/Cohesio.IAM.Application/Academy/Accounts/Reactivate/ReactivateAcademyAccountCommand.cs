using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.Reactivate;

/// <summary>Command reactivating an administratively suspended Academy account.</summary>
public sealed record ReactivateAcademyAccountCommand(Guid AcademyId, Guid AccountId) : ICommand;

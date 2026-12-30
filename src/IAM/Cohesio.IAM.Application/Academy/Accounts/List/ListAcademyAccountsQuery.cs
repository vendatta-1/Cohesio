using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.List;

/// <summary>Lists all Academy-local accounts inside the target Academy.</summary>
public sealed record ListAcademyAccountsQuery(Guid AcademyId) : IQuery<IReadOnlyList<AcademyAccountDto>>;

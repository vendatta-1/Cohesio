using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Accounts.GetById;

/// <summary>Query retrieving an <see cref="AcademyAccountDto"/> within a specific Academy context.</summary>
public sealed record GetAcademyAccountByIdQuery(Guid AcademyId, Guid AccountId) : IQuery<AcademyAccountDto>;

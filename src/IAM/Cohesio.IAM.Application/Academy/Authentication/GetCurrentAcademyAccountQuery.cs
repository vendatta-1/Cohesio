using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Query to retrieve safe profile and membership summary metadata for the currently authenticated Academy account.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
public sealed record GetCurrentAcademyAccountQuery(Guid AcademyId) : IQuery<AcademyCurrentAccountDto>;

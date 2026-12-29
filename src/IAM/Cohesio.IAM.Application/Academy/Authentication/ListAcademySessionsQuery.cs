using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Query to list safe authentication session metadata for the currently authenticated Academy account.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
public sealed record ListAcademySessionsQuery(Guid AcademyId) : IQuery<IReadOnlyList<AuthSessionDto>>;

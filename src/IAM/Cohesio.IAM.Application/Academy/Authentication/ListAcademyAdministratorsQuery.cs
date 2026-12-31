using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Query returning all active Academy Administrators holding the <c>academy_admin</c> role
/// for a specified Academy, authorized for owning Tenant or Platform actors.
/// </summary>
public sealed record ListAcademyAdministratorsQuery(Guid AcademyId)
    : IQuery<IReadOnlyList<AcademyAdministratorDto>>;

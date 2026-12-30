using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Persons;

/// <summary>Lists all <see cref="Domain.Person"/> records belonging to an Academy.</summary>
public sealed record ListPersonsQuery(Guid AcademyId) : IQuery<IReadOnlyList<PersonDto>>;

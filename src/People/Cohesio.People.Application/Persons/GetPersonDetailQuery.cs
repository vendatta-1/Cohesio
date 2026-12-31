using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Persons;

/// <summary>Query loading one Person together with their Student/Instructor profiles and linked Academy account.</summary>
public sealed record GetPersonDetailQuery(Guid AcademyId, Guid PersonId) : IQuery<PersonDetailDto>;

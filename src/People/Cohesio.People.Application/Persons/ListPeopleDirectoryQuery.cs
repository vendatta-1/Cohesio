using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Persons;

/// <summary>Query listing all Persons in an Academy enriched with Student/Instructor profile flags and account links.</summary>
public sealed record ListPeopleDirectoryQuery(Guid AcademyId) : IQuery<IReadOnlyList<PersonDetailDto>>;

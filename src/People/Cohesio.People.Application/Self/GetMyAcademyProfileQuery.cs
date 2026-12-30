using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Self;

/// <summary>Retrieves the currently authenticated Academy user's linked <see cref="Domain.Person"/> and profiles.</summary>
public sealed record GetMyAcademyProfileQuery(Guid AcademyId) : IQuery<MyAcademyProfileDto>;

using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.People.Application.Persons;

/// <summary>Creates a new Academy-scoped <see cref="Domain.Person"/> record (staff/admin workflow).</summary>
public sealed record CreatePersonCommand(
    Guid AcademyId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? AvatarUrl) : ICommand<Guid>;

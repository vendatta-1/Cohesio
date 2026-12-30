using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.People.Application.Errors;

/// <summary>Standardized Result error factories for People use cases.</summary>
public static class PeopleErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new PeopleErrorCode("People.ActorRequired"), "An authenticated Academy actor is required.");

    public static Error WrongAcademyContext() =>
        Error.Forbidden(new PeopleErrorCode("People.WrongAcademyContext"), "Actor does not belong to the requested Academy.");

    public static Error PersonNotFound(Guid id) =>
        Error.NotFound(new PeopleErrorCode("People.PersonNotFound"), $"Person '{id}' was not found in this Academy.");

    public static Error AssociationConflict() =>
        Error.Conflict(new PeopleErrorCode("People.AssociationConflict"), "Person or Academy account is already linked.");
}

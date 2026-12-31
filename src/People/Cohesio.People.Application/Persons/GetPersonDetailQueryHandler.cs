using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Dtos;
using Cohesio.People.Application.Errors;

namespace Cohesio.People.Application.Persons;

/// <summary>Handles <see cref="GetPersonDetailQuery"/>.</summary>
public sealed class GetPersonDetailQueryHandler(IPeopleRepository peopleRepository)
    : IQueryHandler<GetPersonDetailQuery, PersonDetailDto>
{
    /// <inheritdoc />
    public async Task<Result<PersonDetailDto>> Handle(GetPersonDetailQuery request, CancellationToken cancellationToken)
    {
        var person = await peopleRepository.GetPersonByIdAsync(request.AcademyId, request.PersonId, cancellationToken);
        if (person is null)
            return Result.Failure<PersonDetailDto>(PeopleErrors.PersonNotFound(request.PersonId));

        var student = await peopleRepository.GetStudentProfileAsync(person.Id, cancellationToken);
        var instructor = await peopleRepository.GetInstructorProfileAsync(person.Id, cancellationToken);
        var associations = await peopleRepository.ListActiveAssociationsAsync(request.AcademyId, cancellationToken);
        var link = associations.FirstOrDefault(a => a.PersonId == person.Id);

        return Result.Success(new PersonDetailDto(
            PersonDto.FromEntity(person),
            student is not null,
            student?.EducationLevel,
            student?.Bio,
            instructor is not null,
            instructor?.Headline,
            instructor?.Biography,
            instructor?.Qualifications,
            instructor?.AreasOfExpertise,
            link?.AcademyAccountId));
    }
}

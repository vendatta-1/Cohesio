using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Persons;

/// <summary>Handles <see cref="ListPeopleDirectoryQuery"/>.</summary>
public sealed class ListPeopleDirectoryQueryHandler(IPeopleRepository peopleRepository)
    : IQueryHandler<ListPeopleDirectoryQuery, IReadOnlyList<PersonDetailDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PersonDetailDto>>> Handle(
        ListPeopleDirectoryQuery request,
        CancellationToken cancellationToken)
    {
        var persons = await peopleRepository.ListPersonsAsync(request.AcademyId, cancellationToken);
        var students = await peopleRepository.ListStudentProfilesAsync(request.AcademyId, cancellationToken);
        var instructors = await peopleRepository.ListInstructorProfilesAsync(request.AcademyId, cancellationToken);
        var associations = await peopleRepository.ListActiveAssociationsAsync(request.AcademyId, cancellationToken);

        var studentMap = students.ToDictionary(s => s.PersonId);
        var instructorMap = instructors.ToDictionary(i => i.PersonId);
        var linkMap = associations.GroupBy(a => a.PersonId).ToDictionary(g => g.Key, g => g.First().AcademyAccountId);

        IReadOnlyList<PersonDetailDto> results = persons.Select(p =>
        {
            studentMap.TryGetValue(p.Id, out var s);
            instructorMap.TryGetValue(p.Id, out var i);
            var hasLink = linkMap.TryGetValue(p.Id, out var accId);

            return new PersonDetailDto(
                PersonDto.FromEntity(p),
                s is not null,
                s?.EducationLevel,
                s?.Bio,
                i is not null,
                i?.Headline,
                i?.Biography,
                i?.Qualifications,
                i?.AreasOfExpertise,
                hasLink ? accId : null);
        }).ToList();

        return Result.Success(results);
    }
}

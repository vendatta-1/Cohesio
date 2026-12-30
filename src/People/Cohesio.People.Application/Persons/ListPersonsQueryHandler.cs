using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Persons;

/// <summary>Handles <see cref="ListPersonsQuery"/>.</summary>
public sealed class ListPersonsQueryHandler(IPeopleRepository peopleRepository)
    : IQueryHandler<ListPersonsQuery, IReadOnlyList<PersonDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PersonDto>>> Handle(ListPersonsQuery request, CancellationToken cancellationToken)
    {
        var persons = await peopleRepository.ListPersonsAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<PersonDto> dtos = persons.Select(PersonDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}

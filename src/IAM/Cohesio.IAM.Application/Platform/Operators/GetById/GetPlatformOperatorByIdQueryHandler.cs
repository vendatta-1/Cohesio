using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Operators.GetById;

public sealed class GetPlatformOperatorByIdQueryHandler(
    IPlatformOperatorRepository operatorRepository)
    : IQueryHandler<GetPlatformOperatorByIdQuery, PlatformOperatorDto>
{
    public async Task<Result<PlatformOperatorDto>> Handle(
        GetPlatformOperatorByIdQuery request,
        CancellationToken cancellationToken)
    {
        if (request.OperatorId == Guid.Empty)
            return Result.Failure<PlatformOperatorDto>(PlatformIamErrors.OperatorNotFound(request.OperatorId));

        var entity = await operatorRepository.GetByIdAsync(new PlatformOperatorId(request.OperatorId), cancellationToken);
        if (entity is null)
            return Result.Failure<PlatformOperatorDto>(PlatformIamErrors.OperatorNotFound(request.OperatorId));

        return Result.Success(PlatformOperatorDto.FromEntity(entity));
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Application.Academy.Accounts.GetById;

/// <summary>Handles <see cref="GetAcademyAccountByIdQuery"/> ensuring the account belongs to the requested Academy.</summary>
public sealed class GetAcademyAccountByIdQueryHandler(
    IAcademyAccountRepository accountRepository) : IQueryHandler<GetAcademyAccountByIdQuery, AcademyAccountDto>
{
    /// <summary>Returns the Academy account DTO or NotFound when missing or owned by another Academy.</summary>
    public async Task<Result<AcademyAccountDto>> Handle(GetAcademyAccountByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.AccountId == Guid.Empty)
            return Result.Failure<AcademyAccountDto>(AcademyIamErrors.AccountNotFound(request.AccountId));

        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(request.AccountId), cancellationToken);
        if (account is null || account.AcademyId != request.AcademyId)
            return Result.Failure<AcademyAccountDto>(AcademyIamErrors.AccountNotFound(request.AccountId));

        return Result.Success(AcademyAccountDto.FromEntity(account));
    }
}

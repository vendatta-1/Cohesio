using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Application.Tenant.Accounts.GetById;

/// <summary>
/// Handles <see cref="GetTenantAccountByIdQuery"/> by loading the Tenant account and mapping it to a read DTO.
/// </summary>
public sealed class GetTenantAccountByIdQueryHandler(
    ITenantAccountRepository accountRepository) : IQueryHandler<GetTenantAccountByIdQuery, TenantAccountDto>
{
    /// <summary>Returns the requested Tenant account DTO or a NotFound failure result.</summary>
    public async Task<Result<TenantAccountDto>> Handle(GetTenantAccountByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.AccountId == Guid.Empty)
            return Result.Failure<TenantAccountDto>(TenantIamErrors.AccountNotFound(request.AccountId));

        var account = await accountRepository.GetByIdAsync(new TenantAccountId(request.AccountId), cancellationToken);
        if (account is null)
            return Result.Failure<TenantAccountDto>(TenantIamErrors.AccountNotFound(request.AccountId));

        return Result.Success(TenantAccountDto.FromEntity(account));
    }
}

using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantAccountRepository
{
    Task<TenantAccount?> GetByIdAsync(TenantAccountId id, CancellationToken cancellationToken = default);
    Task<TenantAccount?> GetByIdentityUserIdAsync(TenantIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByIdentityUserIdAsync(TenantIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task AddAsync(TenantAccount account, CancellationToken cancellationToken = default);
}

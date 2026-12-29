using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Infrastructure.Auditing;

/// <summary>
/// Populates standard UTC creation and modification audit metadata on tracked auditable entities before saving changes.
/// </summary>
public sealed class AuditingSaveChangesInterceptor(
    ILogger<AuditingSaveChangesInterceptor> logger,
    ICurrentActor currentActor,
    IClock clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditing(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditing(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditing(DbContext? context)
    {
        if (context is null)
            return;

        var entries = context.ChangeTracker.Entries<IAuditableEntity>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .ToList();

        if (entries.Count == 0)
            return;

        var actor = currentActor.Actor;
        if (actor is null)
        {
            logger.LogError("Attempted to save {Count} auditable entities without a resolved current actor.", entries.Count);
            throw new InvalidOperationException(
                "Cannot save auditable entities without a current actor.");
        }

        var now = clock.UtcNow;

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAtUtc == default && entry.Entity.CreatedBy is null)
                    {
                        entry.Entity.SetCreatedAudit(now, actor);
                    }
                    break;

                case EntityState.Modified:
                    entry.Property(nameof(IAuditableEntity.CreatedAtUtc)).IsModified = false;
                    entry.Entity.SetModifiedAudit(now, actor);
                    break;
            }
        }
    }
}

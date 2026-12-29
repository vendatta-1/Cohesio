using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Infrastructure.Auditing;

/// <summary>
/// Populates standard UTC creation and modification audit metadata on tracked auditable entities before saving changes.
/// Preserves explicit domain-populated audit metadata during unauthenticated system workflows (such as public registration
/// or email verification) while failing closed if any entity lacks audit metadata and no current actor is resolved.
/// </summary>
public sealed class AuditingSaveChangesInterceptor(
    ILogger<AuditingSaveChangesInterceptor> logger,
    ICurrentActor currentActor,
    IClock clock) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ApplyAuditing(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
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
        var now = clock.UtcNow;

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAtUtc == default || entry.Entity.CreatedBy is null)
                    {
                        if (actor is null)
                            ThrowMissingActor(entries.Count);

                        entry.Entity.SetCreatedAudit(now, actor!);
                    }
                    break;

                case EntityState.Modified:
                    entry.Property(nameof(IAuditableEntity.CreatedAtUtc)).IsModified = false;

                    if (actor is not null)
                    {
                        entry.Entity.SetModifiedAudit(now, actor);
                    }
                    else if (entry.Entity.ModifiedAtUtc is null || entry.Entity.ModifiedBy is null)
                    {
                        ThrowMissingActor(entries.Count);
                    }
                    break;
            }
        }
    }

    private void ThrowMissingActor(int count)
    {
        logger.LogError(
            "Attempted to save {Count} auditable entities without a resolved current actor or explicit domain audit metadata.",
            count);
        throw new InvalidOperationException(
            "Cannot save auditable entities without a current actor.");
    }
}
